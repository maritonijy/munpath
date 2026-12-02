using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MunPath.Services.Admin;

namespace MunPath.Controllers;

/// <summary>School, program and academic analysis in one focused workspace.</summary>
[Authorize(Roles = "Admin")]
public sealed class AdminAnalyticsController : Controller
{
    private readonly AdminAnalyticsService _analytics;

    public AdminAnalyticsController(AdminAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpGet("/Admin/Analytics")]
    public async Task<IActionResult> Index(int? schoolId, string? strand, string? program, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        ViewData["ActiveDashboardNav"] = "admin-analytics";
        ViewData["Title"] = "School & program analytics";
        var filter = AdminQuery.Filter(schoolId, strand, program, from, to);
        return View(await _analytics.LoadAsync(filter, cancellationToken));
    }
}
