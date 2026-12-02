using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Admin;
using MunPath.Services.Admin;
using MunPath.Services.Assessment;
using MunPath.Services.Recommendation;

namespace MunPath.Controllers;

/// <summary>
/// Saved assessment submissions. Every view reads the stored snapshot, so later
/// model or question changes cannot rewrite a historical result.
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class AdminRecordsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly AdminRecordsService _records;
    private readonly AdminAnalyticsService _analytics;
    private readonly AssessmentPdfService _pdf;
    private readonly AdminActivityLogger _log;

    public AdminRecordsController(
        ApplicationDbContext db,
        AdminRecordsService records,
        AdminAnalyticsService analytics,
        AssessmentPdfService pdf,
        AdminActivityLogger log)
    {
        _db = db;
        _records = records;
        _analytics = analytics;
        _pdf = pdf;
        _log = log;
    }

    [HttpGet("/Admin/Records")]
    public async Task<IActionResult> Index(
        string? q, int? schoolId, string? strand, string? program,
        DateOnly? from, DateOnly? to, int page = 1, string sort = "date_desc",
        CancellationToken cancellationToken = default)
    {
        ViewData["ActiveDashboardNav"] = "admin-records";
        ViewData["Title"] = "Assessment records";

        var filter = new AdminRecordFilter(q, schoolId, strand, program, from, to, page, 20, sort);
        var result = await _records.SearchAsync(filter, cancellationToken);

        return View(new AdminRecordsPageModel(
            result,
            await _analytics.GetSchoolOptionsAsync(cancellationToken),
            await _analytics.GetProgramOptionsAsync(cancellationToken),
            q, schoolId, strand, program, from, to, sort));
    }

    [HttpGet("/Admin/Records/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var detail = await _records.GetRecordAsync(id, cancellationToken);
        if (detail is null) return NotFound();

        ViewData["ActiveDashboardNav"] = "admin-records";
        ViewData["Title"] = $"Assessment record #{id}";
        return View(detail);
    }

    [HttpGet("/Admin/Records/Compare")]
    public async Task<IActionResult> Compare(int earlierId, int laterId, CancellationToken cancellationToken)
    {
        if (earlierId == laterId) return BadRequest();
        var earlier = await _records.GetRecordAsync(earlierId, cancellationToken);
        var later = await _records.GetRecordAsync(laterId, cancellationToken);
        if (earlier is null || later is null) return NotFound();
        if (earlier.StudentId != later.StudentId)
        {
            return BadRequest("Only assessments of the same student can be compared.");
        }

        if (earlier.CompletedAtUtc > later.CompletedAtUtc)
        {
            (earlier, later) = (later, earlier);
        }

        ViewData["ActiveDashboardNav"] = "admin-records";
        ViewData["Title"] = "Compare assessments";
        return View(new AdminRecordComparison(earlier, later));
    }

    [HttpGet("/Admin/Records/{id:int}/Pdf")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ExportPdf(int id, CancellationToken cancellationToken)
    {
        var row = await _db.AssessmentHistory.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (row is null) return NotFound();

        var student = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(user => user.Id == row.UserId, cancellationToken);
        if (student is null) return NotFound();

        var request = AdminAnalyticsService.DeserializeAnswers(row.AnswersJson);
        var interests = System.Text.Json.JsonSerializer
            .Deserialize<Dictionary<string, int>>(row.InterestProfileJson) ?? [];
        var recommendations = AdminAnalyticsService.DeserializeRecommendations(row.RecommendationsJson).ToList();
        var completedAt = DateTime.SpecifyKind(row.CompletedAtUtc, DateTimeKind.Utc).ToLocalTime();

        var responses = AdminRecordsService.AcademicLines(request ?? new MunPath.DTOs.Recommendation.RecommendationRequestDto())
            .Concat(AdminRecordsService.InterestLines(request ?? new MunPath.DTOs.Recommendation.RecommendationRequestDto()))
            .Concat(AdminRecordsService.SkillLines(request ?? new MunPath.DTOs.Recommendation.RecommendationRequestDto()))
            .Select(line => new AssessmentResponse(line.Section, line.Name, line.Score, line.Maximum))
            .ToList();

        var report = new AssessmentReportData(
            $"{student.FirstName} {student.LastName}".Trim(),
            student.Email,
            student.EmailVerified,
            row.AssessmentType,
            completedAt,
            request?.SHSStrand,
            interests,
            responses,
            recommendations,
            DateTime.Now);

        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        await _log.LogAsync(AdminActivityLogModel.Report, "Assessment PDF exported",
            $"Assessment #{row.Id} for {student.FirstName} {student.LastName} was exported as PDF.",
            "AssessmentHistory", row.Id.ToString(), cancellationToken: cancellationToken);

        return File(_pdf.Generate(report), "application/pdf",
            $"MunPath-Assessment-{student.LastName}-{completedAt:yyyyMMdd}.pdf");
    }

    private int? CurrentUserId() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}

public sealed record AdminRecordsPageModel(
    AdminRecordPage Page,
    IReadOnlyList<AdminSchoolOption> Schools,
    IReadOnlyList<AdminLabelCount> Programs,
    string? Query, int? SchoolId, string? Strand, string? Program,
    DateOnly? From, DateOnly? To, string Sort);

public sealed record AdminRecordComparison(AdminRecordDetail Earlier, AdminRecordDetail Later);
