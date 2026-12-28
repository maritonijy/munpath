using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Security;
using MunPath.Models.User;

namespace MunPath.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AdminSecurityController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public AdminSecurityController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] string? category,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        ViewData["ActiveDashboardNav"] = "security-counters";
        var allCounters = await _dbContext.SecurityAttackCounters
            .AsNoTracking()
            .OrderByDescending(counter => counter.EventCount)
            .ThenBy(counter => counter.AttackCategory)
            .ThenBy(counter => counter.AttackType)
            .ToListAsync();

        var categories = allCounters
            .Select(counter => counter.AttackCategory)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value)
            .ToList();

        var counters = allCounters
            .Where(counter => string.IsNullOrWhiteSpace(category)
                || counter.AttackCategory.Equals(category, StringComparison.OrdinalIgnoreCase))
            .Where(counter => IsWithinDateRange(counter.FirstDetectedAtUtc, counter.LastDetectedAtUtc, from, to))
            .ToList();

        var eventsQuery = _dbContext.SecuritySignalEvents
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
            eventsQuery = eventsQuery.Where(signal => signal.AttackCategory == category);

        if (from.HasValue)
        {
            var fromUtc = new DateTimeOffset(
                from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            eventsQuery = eventsQuery.Where(signal => signal.OccurredAtUtc >= fromUtc);
        }

        if (to.HasValue)
        {
            var toUtcExclusive = new DateTimeOffset(
                to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            eventsQuery = eventsQuery.Where(signal => signal.OccurredAtUtc < toUtcExclusive);
        }

        var eventModels = await eventsQuery
            .OrderByDescending(signal => signal.OccurredAtUtc)
            .Take(100)
            .ToListAsync();

        var userIds = eventModels
            .Where(signal => signal.UserId.HasValue)
            .Select(signal => signal.UserId!.Value)
            .Distinct()
            .ToList();
        var users = await _dbContext.Users
            .AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id);

        var philippinesTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "Singapore Standard Time" : "Asia/Manila");
        var events = eventModels
            .Select(signal => new SecuritySignalEventRowViewModel(
                signal.Id,
                signal.AttackType,
                signal.AttackCategory,
                TimeZoneInfo.ConvertTime(signal.OccurredAtUtc, philippinesTimeZone)
                    .ToString("MMM d, yyyy h:mm tt"),
                MaskAccount(signal.UserId, users.GetValueOrDefault(signal.UserId ?? 0)),
                signal.Result,
                signal.RouteFeature,
                "Not recorded"))
            .ToList();

        return View(new SecurityCountersPageViewModel(
            counters.Sum(counter => counter.EventCount),
            counters,
            events,
            categories,
            category,
            from,
            to));
    }

    private static bool IsWithinDateRange(
        DateTimeOffset firstDetected,
        DateTimeOffset lastDetected,
        DateOnly? from,
        DateOnly? to)
    {
        if (from.HasValue)
        {
            var fromUtc = new DateTimeOffset(
                from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            if (lastDetected < fromUtc)
                return false;
        }

        if (to.HasValue)
        {
            var toUtcExclusive = new DateTimeOffset(
                to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            if (firstDetected >= toUtcExclusive)
                return false;
        }

        return true;
    }

    private static string MaskAccount(int? userId, UserModel? user)
    {
        if (user is null)
            return userId.HasValue ? $"User #{userId}" : "Unknown / unauthenticated";

        var email = user.Email.Trim();
        var at = email.IndexOf('@');
        if (at <= 0 || at == email.Length - 1)
            return $"User #{user.Id}";

        return $"{email[0]}***{email[at..]}";
    }
}
