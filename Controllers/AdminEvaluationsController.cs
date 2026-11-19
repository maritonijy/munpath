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
    public async Task<IActionResult> Index()
    {
        ViewData["ActiveDashboardNav"] = "admin-evaluations";
        var submissions = await _dbContext.SystemEvaluations
            .AsNoTracking()
            .OrderByDescending(item => item.SubmittedAtUtc)
            .ToListAsync();

        var model = submissions.Select(item =>
        {
            var ratings = DeserializeRatings(item.RatingsJson);
            var validRatings = ratings.Where(rating => rating is >= 1 and <= 5).Select(rating => rating!.Value).ToArray();
            return new EvaluationSubmissionSummary(
                item.Id,
                item.RespondentType,
                item.RespondentName,
                item.Position,
                item.EvaluationDate,
                item.SubmittedAtUtc,
                validRatings.Length == 0 ? null : validRatings.Average());
        }).ToArray();

        return View(new EvaluationSubmissionGroups(
            model.Where(item => item.RespondentType == "actual-user").ToArray(),
            model.Where(item => item.RespondentType == "it-professional").ToArray()));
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
}
