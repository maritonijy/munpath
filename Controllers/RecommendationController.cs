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
using MunPathProject.Models;

namespace MunPath.Controllers;

[Authorize]
public class RecommendationController : Controller
{
    private readonly RecommendationService _recommender;
    private readonly ApplicationDbContext _dbContext;

    public RecommendationController(
        RecommendationService recommender,
        ApplicationDbContext dbContext)
    {
        _recommender = recommender;
        _dbContext = dbContext;
    }

    [HttpGet("/Recommendation")]
    public IActionResult Index()
    {
        return View(AssessmentJourneyBuilder.Build(new RecommendationRequestDto(), DraftKey()));
    }

    [HttpPost("/Recommendation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(RecommendationRequestDto request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Forbid();
        }

        // The strand is optional. An empty value means the student skipped that question.
        if (string.IsNullOrWhiteSpace(request.SHSStrand))
        {
            request.SHSStrand = "UNSPECIFIED";
            ModelState.Remove(nameof(request.SHSStrand));
        }

        var academicFields = AcademicQuizCatalog.Questions.Select(question => AcademicQuizCatalog.FieldName(question.Id)).ToArray();
        var aptitudeFields = AptitudeCatalog.Questions.Select(question => AptitudeCatalog.FieldName(question.Id)).ToArray();
        var situationalFields = SituationalCatalog.Scenarios.Select(scenario => SituationalCatalog.FieldName(scenario.Id)).ToArray();
        var interestFields = AssessmentJourneyBuilder.InterestItems.Select(item => item.Field).ToArray();
        var skillFields = AssessmentJourneyBuilder.SkillItems.Select(item => item.Field).ToArray();

        var unanswered = CountMissing(academicFields)
            + CountMissing(aptitudeFields)
            + CountMissing(situationalFields)
            + CountMissing(interestFields)
            + CountMissing(skillFields);

        if (unanswered > 0)
        {
            ModelState.AddModelError(string.Empty,
                $"There {(unanswered == 1 ? "is 1 question" : $"are {unanswered} questions")} still unanswered. " +
                "Use the review screen to jump back to them, then submit again.");
        }

        if (!ModelState.IsValid)
        {
            return View(AssessmentJourneyBuilder.Build(request, DraftKey(), restoreAnswers: true));
        }

        // Academic scores are counted here from the chosen options. The model inputs keep
        // exactly the same meaning and range as before: correct answers out of two per subject.
        var academic = AcademicQuizCatalog.ScoreAll(ReadAnswers(academicFields));
        request.ScoreMath = academic["Math"];
        request.ScoreScience = academic["Science"];
        request.ScoreEnglish = academic["English"];
        request.ScoreFilipino = academic["Filipino"];
        request.ScoreSocialSci = academic["SocialSci"];
        request.ScoreHardware = academic["Hardware"];
        request.ScoreSoftware = academic["Software"];
        request.ScoreAccounting = academic["Accounting"];

        var aptitudeAnswers = ReadAnswers(aptitudeFields);
        var (aptitudeCorrect, aptitudeTotals) = ScoreAptitude(aptitudeAnswers);
        var situationalApproaches = ReadSituationalApproaches(ReadAnswers(situationalFields));

        // Unchanged: the same trained model, the same features, the same top three output.
        var recommendations = _recommender.Recommend(request.ToStudentInput());

        var completedAt = DateTime.UtcNow;
        var serializedRecommendations = JsonSerializer.Serialize(recommendations);
        _dbContext.AssessmentHistory.Add(new AssessmentHistoryModel
        {
            UserId = userId,
            AssessmentType = "Career Interest Assessment",
            CompletedAtUtc = completedAt,
            AnswersJson = JsonSerializer.Serialize(request),
            InterestProfileJson = JsonSerializer.Serialize(request.ToInterestProfile()),
            RecommendationsJson = serializedRecommendations
        });

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        var academicRecord = await _dbContext.studentAcademicRecords
            .SingleOrDefaultAsync(record => record.UserId == userId);

        if (academicRecord == null)
        {
            academicRecord = new StudentAcademicRecord { UserId = userId };
            _dbContext.studentAcademicRecords.Add(academicRecord);
        }

        academicRecord.Strand = request.SHSStrand;
        academicRecord.InterestProfile = JsonSerializer.Serialize(request.ToInterestProfile());

        await _dbContext.StudentProgramMatches
            .Where(match => match.UserId == userId)
            .ExecuteDeleteAsync();

        _dbContext.StudentProgramMatches.AddRange(recommendations.Select(match =>
            new StudentProgramMatchModel
            {
                UserId = userId,
                ProgramCode = match.Program,
                Score = match.Score
            }));
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        var results = AssessmentInsights.Build(
            request,
            recommendations,
            aptitudeCorrect,
            aptitudeTotals,
            aptitudeAnswers,
            situationalApproaches,
            DraftKey());

        return View("Results", results);
    }

    private string DraftKey() =>
        TryGetUserId(out var userId) ? $"munpath.assessment.v2.{userId}" : "munpath.assessment.v2";

    private bool TryGetUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    /// <summary>Counts questions the form did not send an answer for.</summary>
    private int CountMissing(IEnumerable<string> fieldNames)
    {
        if (!Request.HasFormContentType) return fieldNames.Count();
        return fieldNames.Count(fieldName => string.IsNullOrWhiteSpace(Request.Form[fieldName]));
    }

    private IReadOnlyDictionary<string, string> ReadAnswers(IEnumerable<string> fieldNames)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!Request.HasFormContentType) return values;

        foreach (var fieldName in fieldNames)
        {
            var value = Request.Form[fieldName].ToString();
            if (!string.IsNullOrWhiteSpace(value)) values[fieldName] = value;
        }

        return values;
    }

    private static (Dictionary<string, int> Correct, Dictionary<string, int> Totals) ScoreAptitude(
        IReadOnlyDictionary<string, string> answers)
    {
        var correct = new Dictionary<string, int>(StringComparer.Ordinal);
        var totals = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var domain in AptitudeCatalog.Domains)
        {
            var questions = AptitudeCatalog.ForDomain(domain.Key);
            totals[domain.Key] = questions.Count;
            correct[domain.Key] = questions.Count(question =>
                answers.TryGetValue(AptitudeCatalog.FieldName(question.Id), out var posted) &&
                int.TryParse(posted, out var chosen) &&
                chosen == question.CorrectOption);
        }

        return (correct, totals);
    }

    private static Dictionary<string, string> ReadSituationalApproaches(
        IReadOnlyDictionary<string, string> answers)
    {
        var approaches = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var scenario in SituationalCatalog.Scenarios)
        {
            if (!answers.TryGetValue(SituationalCatalog.FieldName(scenario.Id), out var posted)) continue;
            if (!int.TryParse(posted, out var chosen)) continue;
            if (chosen < 0 || chosen >= scenario.Options.Count) continue;
            approaches[scenario.Id] = scenario.Options[chosen].Approach;
        }

        return approaches;
    }
}
