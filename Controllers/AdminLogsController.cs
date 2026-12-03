using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Admin;

namespace MunPath.Controllers;

/// <summary>
/// Read-only activity trail. There is no edit or delete action: the log is evidence,
/// not editable content.
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class AdminLogsController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminLogsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("/Admin/Logs")]
    public async Task<IActionResult> Index(
        string? q, string? category, DateOnly? from, DateOnly? to,
        int page = 1, CancellationToken cancellationToken = default)
    {
        ViewData["ActiveDashboardNav"] = "admin-logs";
        ViewData["Title"] = "Activity logs";

        const int pageSize = 25;
        page = Math.Max(1, page);
        var query = _db.AdminActivityLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(log =>
                log.Description.Contains(term) || log.ActorName.Contains(term) ||
                log.Action.Contains(term) || (log.EntityId != null && log.EntityId == term));
        }

        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(log => log.Category == category);

        if (from is DateOnly fromDate)
        {
            var fromUtc = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(log => log.CreatedAtUtc >= fromUtc);
        }

        if (to is DateOnly toDate)
        {
            var toUtc = toDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(log => log.CreatedAtUtc <= toUtc);
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(log => log.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var categories = await _db.AdminActivityLogs.AsNoTracking()
            .Select(log => log.Category)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync(cancellationToken);

        return View(new AdminLogsPageModel(rows, total, page, pageSize,
            (int)Math.Ceiling(total / (double)pageSize), categories, q, category, from, to));
    }
}

public sealed record AdminLogsPageModel(
    IReadOnlyList<AdminActivityLogModel> Rows, int Total, int Page, int PageSize, int PageCount,
    IReadOnlyList<string> Categories, string? Query, string? Category, DateOnly? From, DateOnly? To);
