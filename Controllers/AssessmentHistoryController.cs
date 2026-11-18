using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.DTOs.Recommendation;
using MunPath.Models.Recommendation;

namespace MunPath.Controllers;

[Authorize]
public class AssessmentHistoryController : Controller
{
    private readonly ApplicationDbContext _db;

    public AssessmentHistoryController(ApplicationDbContext db) => _db = db;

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
        var scores = request is null ? Array.Empty<(string, string, int, int)>() : new[]
        {
            ("Subject knowledge", "Mathematics", request.ScoreMath, 2), ("Subject knowledge", "Science", request.ScoreScience, 2),
            ("Subject knowledge", "English", request.ScoreEnglish, 2), ("Subject knowledge", "Filipino", request.ScoreFilipino, 2),
            ("Subject knowledge", "Social sciences", request.ScoreSocialSci, 2), ("Subject knowledge", "Hardware", request.ScoreHardware, 2),
            ("Subject knowledge", "Software", request.ScoreSoftware, 2), ("Subject knowledge", "Accounting", request.ScoreAccounting, 2),
            ("Interest ratings", "Hands-on", request.IntHandsOn, 5), ("Interest ratings", "Research", request.IntResearch, 5),
            ("Interest ratings", "Creative", request.IntCreative, 5), ("Interest ratings", "Helping", request.IntHelping, 5),
            ("Interest ratings", "Business", request.IntBusiness, 5), ("Interest ratings", "Organized", request.IntOrganized, 5),
            ("Interest ratings", "Law", request.IntLaw, 5), ("Interest ratings", "Civic", request.IntCivic, 5),
            ("Interest ratings", "Technology", request.IntTech, 5), ("Interest ratings", "Understanding people", request.IntMind, 5),
            ("Skills", "Problem solving", request.SkillProblemSolving, 5), ("Skills", "Communication", request.SkillCommunication, 5),
            ("Skills", "Creativity", request.SkillCreativity, 5), ("Skills", "Leadership", request.SkillLeadership, 5),
            ("Skills", "Numeracy", request.SkillNumeracy, 5), ("Skills", "Caring", request.SkillCaring, 5)
        };
        return View(new AssessmentHistoryResultViewModel(ToItem(row), scores));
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
        JsonSerializer.Deserialize<List<MunPath.Services.Recommendation.ProgramScore>>(row.RecommendationsJson) ?? new());
}
