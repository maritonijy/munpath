using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.DTOs.Recommendation;
using MunPath.Models.Recommendation;
using MunPath.Services.Recommendation;
using MunPath.Models.Admin;
using MunPath.Services.Admin;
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
        return View(new RecommendationRequestDto());
    }
    

    [HttpPost("/Recommendation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(RecommendationRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return View(request);
        }

        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Forbid();
        }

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

        return View("Results", recommendations);
    }
}
