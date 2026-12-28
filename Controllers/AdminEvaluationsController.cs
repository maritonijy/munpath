using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Evaluation;
using MunPath.Services.Evaluation;

namespace MunPath.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AdminEvaluationsController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly EvaluationPdfService _pdfService;

    public AdminEvaluationsController(ApplicationDbContext dbContext, EvaluationPdfService pdfService)
    {
        _dbContext = dbContext;
        _pdfService = pdfService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? evaluatorGroup,
        string? q,
        DateOnly? from,
        DateOnly? to,
        string? status)
    {
        ViewData["ActiveDashboardNav"] = "admin-evaluations";
        var normalizedGroup = evaluatorGroup is "actual-user" or "it-professional"
            ? evaluatorGroup
            : null;
        var normalizedStatus = status is "complete" or "incomplete" or "submitted"
            ? status
            : null;
        var query = _dbContext.SystemEvaluations
            .AsNoTracking()
            .AsQueryable();

        if (normalizedGroup is not null)
            query = query.Where(item => item.RespondentType == normalizedGroup);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(item => item.RespondentName.Contains(term) || item.Position.Contains(term));
            q = term;
        }

        if (from.HasValue)
            query = query.Where(item => item.EvaluationDate >= from.Value);

        if (to.HasValue)
            query = query.Where(item => item.EvaluationDate <= to.Value);

        var submissions = await query
            .OrderByDescending(item => item.SubmittedAtUtc)
            .ToListAsync();

        var model = submissions.Select(item =>
        {
            var ratings = DeserializeRatings(item.RatingsJson);
            var validRatings = ratings.Where(rating => rating is >= 1 and <= 4).Select(rating => rating!.Value).ToArray();
            var instrument = EvaluationInstrument.Find(item.RespondentType);
            var details = ToDetailsPage(item);
            return new EvaluationSubmissionSummary(
                item.Id,
                item.RespondentType,
                item.RespondentName,
                item.Position,
                item.EvaluationDate,
                item.SubmittedAtUtc,
                validRatings.Length == 0 ? null : validRatings.Average(),
                SubmissionStatus(item, instrument),
                details);
        }).Where(item => normalizedStatus is null || normalizedStatus == "submitted" || item.Status == normalizedStatus).ToArray();

        return View(new EvaluationSubmissionGroups(model, normalizedGroup, q, from, to, normalizedStatus));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var item = await _dbContext.SystemEvaluations.AsNoTracking().FirstOrDefaultAsync(entry => entry.Id == id);
        if (item is null) return NotFound();
        var page = ToDetailsPage(item);
        if (page is null) return NotFound();

        ViewData["ActiveDashboardNav"] = "admin-evaluations";
        return View(page);
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Pdf(int id)
    {
        var item = await _dbContext.SystemEvaluations.AsNoTracking().FirstOrDefaultAsync(entry => entry.Id == id);
        if (item is null) return NotFound();
        var page = ToDetailsPage(item);
        if (page is null) return NotFound();

        var pdf = await _pdfService.GenerateAsync(page.Form, page.Instrument, HttpContext.RequestAborted);
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        var respondentType = item.RespondentType == "actual-user" ? "ActualUser" : "ITProfessional";
        return File(pdf, "application/pdf", $"MunPath-Evaluation-{respondentType}-{item.EvaluationDate:yyyyMMdd}-{item.Id}.pdf");
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> AllPdf(string type)
    {
        if (type is not ("actual-user" or "it-professional")) return BadRequest();
        var items = await _dbContext.SystemEvaluations.AsNoTracking()
            .Where(item => item.RespondentType == type)
            .OrderBy(item => item.SubmittedAtUtc)
            .ToListAsync();
        var pages = items.Select(ToDetailsPage).Where(page => page is not null).Cast<EvaluationDetailsPageViewModel>().ToArray();
        if (pages.Length == 0) return NotFound();

        var pdf = await _pdfService.GenerateConsolidatedAsync(pages, HttpContext.RequestAborted);
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        var respondentType = type == "actual-user" ? "ActualUser" : "ITProfessional";
        return File(pdf, "application/pdf", $"MunPath-Evaluations-{respondentType}-All.pdf");
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> FilteredPdf(
        string? evaluatorGroup,
        string? q,
        DateOnly? from,
        DateOnly? to,
        string? status)
    {
        var query = _dbContext.SystemEvaluations.AsNoTracking().AsQueryable();
        var normalizedGroup = evaluatorGroup is "actual-user" or "it-professional" ? evaluatorGroup : null;
        var normalizedStatus = status is "complete" or "incomplete" or "submitted" ? status : null;

        if (normalizedGroup is not null) query = query.Where(item => item.RespondentType == normalizedGroup);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(item => item.RespondentName.Contains(term) || item.Position.Contains(term));
        }
        if (from.HasValue) query = query.Where(item => item.EvaluationDate >= from.Value);
        if (to.HasValue) query = query.Where(item => item.EvaluationDate <= to.Value);

        var pages = (await query.OrderByDescending(item => item.SubmittedAtUtc).ToListAsync())
            .Select(item => new { Item = item, Page = ToDetailsPage(item) })
            .Where(entry => entry.Page is not null && (normalizedStatus is null || normalizedStatus == "submitted" || SubmissionStatus(entry.Item, entry.Page!.Instrument) == normalizedStatus))
            .Select(entry => entry.Page!)
            .ToArray();

        if (pages.Length == 0) return NotFound();
        var pdf = await _pdfService.GenerateConsolidatedAsync(pages, HttpContext.RequestAborted);
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        return File(pdf, "application/pdf", "MunPath-Evaluations-Filtered.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _dbContext.SystemEvaluations.AsNoTracking().FirstOrDefaultAsync(entry => entry.Id == id);
        if (item is null) return NotFound();

        ViewData["ActiveDashboardNav"] = "admin-evaluations";
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _dbContext.SystemEvaluations.FirstOrDefaultAsync(entry => entry.Id == id);
        if (item is null) return NotFound();

        _dbContext.SystemEvaluations.Remove(item);
        await _dbContext.SaveChangesAsync();
        TempData["EvaluationDeleted"] = "The evaluation submission was deleted.";
        return RedirectToAction(nameof(Index));
    }

    private static EvaluationDetailsPageViewModel? ToDetailsPage(SystemEvaluationModel item)
    {
        var instrument = EvaluationInstrument.Find(item.RespondentType);
        if (instrument is null) return null;

        var ratings = DeserializeRatings(item.RatingsJson);
        var normalizedRatings = Enumerable.Range(0, instrument.QuestionCount)
            .Select(index => index < ratings.Count ? ratings[index] : null)
            .ToList();
        var form = new EvaluationFormViewModel
        {
            RespondentType = instrument.Type,
            Name = item.RespondentName,
            Position = item.Position,
            EvaluationDate = item.EvaluationDate.ToDateTime(TimeOnly.MinValue),
            Ratings = normalizedRatings,
            Sections = instrument.Sections,
            Comments = item.Comments,
            ActionTaken = item.ActionTaken,
            OverallRecommendation = item.OverallRecommendation
        };

        return new EvaluationDetailsPageViewModel(item.Id, item.SubmittedAtUtc, instrument, form);
    }

    private static List<int?> DeserializeRatings(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<int?>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string SubmissionStatus(SystemEvaluationModel item, EvaluationInstrument? instrument)
    {
        var ratings = DeserializeRatings(item.RatingsJson);
        var validRatings = ratings.Count(rating => rating is >= 1 and <= 4);
        return instrument is not null && validRatings >= instrument.QuestionCount ? "complete" : "incomplete";
    }
}
