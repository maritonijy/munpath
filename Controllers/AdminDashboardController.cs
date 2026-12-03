using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MunPath.Services.Admin;

namespace MunPath.Controllers;

/// <summary>Administrator analytics home. Every figure is read from live records.</summary>
[Authorize(Roles = "Admin")]
public sealed class AdminDashboardController : Controller
{
    private readonly AdminAnalyticsService _analytics;

    public AdminDashboardController(AdminAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpGet("/Admin")]
    [HttpGet("/Admin/Dashboard")]
    public async Task<IActionResult> Index(int? schoolId, string? strand, string? program, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var filter = AdminQuery.Filter(schoolId, strand, program, from, to);
        ViewData["ActiveDashboardNav"] = "admin-dashboard";
        ViewData["Title"] = "Admin dashboard";
        return View(await _analytics.LoadAsync(filter, cancellationToken));
    }
}

/// <summary>Shared parsing of the dashboard filter query string.</summary>
public static class AdminQuery
{
    public static AdminFilterState Filter(int? schoolId, string? strand, string? program, DateOnly? from, DateOnly? to)
    {
        if (from.HasValue && to.HasValue && from > to)
        {
            (from, to) = (to, from);
        }

        return new AdminFilterState(
            schoolId is > 0 ? schoolId : null,
            string.IsNullOrWhiteSpace(strand) ? null : strand.Trim().ToUpperInvariant(),
            string.IsNullOrWhiteSpace(program) ? null : program.Trim(),
            from,
            to);
    }
}
