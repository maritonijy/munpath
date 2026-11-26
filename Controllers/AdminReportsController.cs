using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MunPath.Models.Admin;
using MunPath.Services.Admin;

namespace MunPath.Controllers;

/// <summary>Filtered downloads built from live records, in PDF or spreadsheet form.</summary>
[Authorize(Roles = "Admin")]
public sealed class AdminReportsController : Controller
{
    private readonly AdminReportService _reports;
    private readonly AdminAnalyticsService _analytics;
    private readonly AdminActivityLogger _log;

    public AdminReportsController(AdminReportService reports, AdminAnalyticsService analytics, AdminActivityLogger log)
    {
        _reports = reports;
        _analytics = analytics;
        _log = log;
    }

    [HttpGet("/Admin/Reports")]
    public async Task<IActionResult> Index(int? schoolId, string? strand, string? program, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        ViewData["ActiveDashboardNav"] = "admin-reports";
        ViewData["Title"] = "Report generation";

        var filter = AdminQuery.Filter(schoolId, strand, program, from, to);
        var data = await _analytics.LoadAsync(filter, cancellationToken);
        return View(new AdminReportsPageModel(AdminReportService.Definitions, data, strand, program));
    }

    [HttpGet("/Admin/Reports/Download")]
    public async Task<IActionResult> Download(
        string kind, string format = "pdf",
        int? schoolId = null, string? strand = null, string? program = null,
        DateOnly? from = null, DateOnly? to = null,
        CancellationToken cancellationToken = default)
    {
        var definition = AdminReportService.Find(kind);
        if (definition is null) return NotFound();

        var filter = AdminQuery.Filter(schoolId, strand, program, from, to);
        var file = await _reports.GenerateAsync(definition.Key, format, filter, cancellationToken);

        await _log.LogAsync(AdminActivityLogModel.Report, "Administrative report generated",
            $"{definition.Title} ({format.ToUpperInvariant()}) was generated. Filters: {AdminAnalyticsService.BuildFilterSummary(filter, await _analytics.GetSchoolOptionsAsync(cancellationToken), filter.ProgramCode)}.",
            "Report", definition.Key, cancellationToken: cancellationToken);

        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        return File(file.Bytes, file.ContentType, file.FileName);
    }
}

public sealed record AdminReportsPageModel(
    IReadOnlyList<AdminReportDefinition> Definitions,
    AdminDashboardData Data,
    string? Strand,
    string? Program);
