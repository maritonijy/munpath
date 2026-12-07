using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.DTOs.Recommendation;
using MunPath.Models.Recommendation;
using MunPath.Services.Assessment;
using MunPath.Services.Recommendation;

namespace MunPath.Controllers;

[Authorize]
public class AssessmentHistoryController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly AssessmentPdfService _assessmentPdf;

    public AssessmentHistoryController(ApplicationDbContext db, AssessmentPdfService assessmentPdf)
    {
        _db = db;
        _assessmentPdf = assessmentPdf;
    }

    [HttpGet("/AssessmentHistory")]
    public async Task<IActionResult> Index()
    {
        if (!TryGetUserId(out var userId)) return Forbid();

        var rows = await _db.AssessmentHistory.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CompletedAtUtc)
            .ToListAsync();
        var all = rows.Select(ToItem).ToList();
        return View(new AssessmentHistoryPageViewModel(all, all.Count,
            all.FirstOrDefault()?.CompletedAtUtc, all.Sum(x => x.Recommendations.Count),
            all));
    }

    [HttpGet("/AssessmentHistory/Results/{id:int}")]
    public async Task<IActionResult> Results(int id)
    {
        if (!TryGetUserId(out var userId)) return Forbid();
        var row = await _db.AssessmentHistory.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (row is null) return NotFound();
        var request = JsonSerializer.Deserialize<RecommendationRequestDto>(row.AnswersJson);
        return View(new AssessmentHistoryResultViewModel(ToItem(row), BuildResponses(request)));
    }

    /// <summary>
    /// Downloads a printable report for one saved assessment. The report is built from
    /// the stored answers and scores, so later model changes cannot alter past results.
    /// </summary>
    [HttpGet("/AssessmentHistory/Export/{id:int}")]
    public async Task<IActionResult> ExportPdf(int id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Forbid();

        var row = await _db.AssessmentHistory.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);
        if (row is null) return NotFound();

        var user = await _db.Users.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null) return NotFound();

        var request = JsonSerializer.Deserialize<RecommendationRequestDto>(row.AnswersJson);
        var interests = JsonSerializer.Deserialize<Dictionary<string, int>>(row.InterestProfileJson) ?? [];
        var recommendations = JsonSerializer.Deserialize<List<ProgramScore>>(row.RecommendationsJson) ?? [];
        var completedAt = DateTime.SpecifyKind(row.CompletedAtUtc, DateTimeKind.Utc).ToLocalTime();

        var report = new AssessmentReportData(
            $"{user.FirstName} {user.LastName}".Trim(),
            user.Email,
            user.EmailVerified,
            row.AssessmentType,
            completedAt,
            request?.SHSStrand,
            interests,
            BuildResponses(request),
            recommendations,
            DateTime.Now);

        var pdf = _assessmentPdf.Generate(report);
        return File(pdf, "application/pdf", $"MunPath_Assessment_{completedAt:yyyy-MM-dd}.pdf");
    }

    [HttpGet("/AssessmentHistory/Compare")]
    public async Task<IActionResult> Compare(int earlierId, int laterId)
    {
        if (!TryGetUserId(out var userId)) return Forbid();
        if (earlierId == laterId) return BadRequest();
        var rows = await _db.AssessmentHistory.AsNoTracking()
            .Where(x => x.UserId == userId && (x.Id == earlierId || x.Id == laterId))
            .ToListAsync();
        if (rows.Count != 2) return NotFound();
        var earlierRow = rows.Single(x => x.Id == earlierId);
        var laterRow = rows.Single(x => x.Id == laterId);
        if (earlierRow.CompletedAtUtc > laterRow.CompletedAtUtc)
            (earlierRow, laterRow) = (laterRow, earlierRow);
        var earlier = ToItem(earlierRow);
        var later = ToItem(laterRow);
        var changes = earlier.InterestProfile.Keys
            .Union(later.InterestProfile.Keys)
            .OrderBy(name => name)
            .Select(name => (name, earlier.InterestProfile.GetValueOrDefault(name), later.InterestProfile.GetValueOrDefault(name)))
            .ToList();
        return View(new AssessmentComparisonViewModel(earlier, later, changes));
    }

    private bool TryGetUserId(out int userId) => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private static AssessmentHistoryItemViewModel ToItem(AssessmentHistoryModel row) => new(
        row.Id, row.AssessmentType, DateTime.SpecifyKind(row.CompletedAtUtc, DateTimeKind.Utc),
        JsonSerializer.Deserialize<Dictionary<string, int>>(row.InterestProfileJson) ?? new(),
        JsonSerializer.Deserialize<List<ProgramScore>>(row.RecommendationsJson) ?? new());

    private static IReadOnlyList<AssessmentResponse> BuildResponses(RecommendationRequestDto? request)
    {
        if (request is null) return [];

        return
        [
            new("Academic readiness inputs", "Mathematics", request.ScoreMath, 2),
            new("Academic readiness inputs", "Science", request.ScoreScience, 2),
            new("Academic readiness inputs", "English", request.ScoreEnglish, 2),
            new("Academic readiness inputs", "Filipino", request.ScoreFilipino, 2),
            new("Academic readiness inputs", "Social sciences", request.ScoreSocialSci, 2),
            new("Academic readiness inputs", "Hardware", request.ScoreHardware, 2),
            new("Academic readiness inputs", "Software", request.ScoreSoftware, 2),
            new("Academic readiness inputs", "Accounting", request.ScoreAccounting, 2),
            new("Interest ratings", "Hands-on", request.IntHandsOn, 5),
            new("Interest ratings", "Research", request.IntResearch, 5),
            new("Interest ratings", "Creative", request.IntCreative, 5),
            new("Interest ratings", "Helping", request.IntHelping, 5),
            new("Interest ratings", "Business", request.IntBusiness, 5),
            new("Interest ratings", "Organized", request.IntOrganized, 5),
            new("Interest ratings", "Law", request.IntLaw, 5),
            new("Interest ratings", "Civic", request.IntCivic, 5),
            new("Interest ratings", "Technology", request.IntTech, 5),
            new("Interest ratings", "Understanding people", request.IntMind, 5),
            new("Skills", "Problem solving", request.SkillProblemSolving, 5),
            new("Skills", "Communication", request.SkillCommunication, 5),
            new("Skills", "Creativity", request.SkillCreativity, 5),
            new("Skills", "Leadership", request.SkillLeadership, 5),
            new("Skills", "Numeracy", request.SkillNumeracy, 5),
            new("Skills", "Caring", request.SkillCaring, 5)
        ];
    }
}
