using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Admin;
using MunPath.Services.Admin;
using MunPath.Services.Recommendation;

namespace MunPath.Controllers;

/// <summary>
/// The model's program labels are fixed. Administrators edit only the descriptive
/// information (focus, duration, careers) attached to each label.
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class AdminProgramsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly AdminAnalyticsService _analytics;
    private readonly AdminActivityLogger _log;

    public AdminProgramsController(ApplicationDbContext db, AdminAnalyticsService analytics, AdminActivityLogger log)
    {
        _db = db;
        _analytics = analytics;
        _log = log;
    }

    [HttpGet("/Admin/Programs")]
    public async Task<IActionResult> Index(string? q, int page = 1, CancellationToken cancellationToken = default)
    {
        ViewData["ActiveDashboardNav"] = "admin-programs";
        ViewData["Title"] = "Program management";

        var data = await _analytics.LoadAsync(new AdminFilterState(), cancellationToken);
        var topCounts = data.TopPrograms
            .Where(item => item.Code is not null)
            .ToDictionary(item => item.Code!, item => item.Count, StringComparer.OrdinalIgnoreCase);

        var profiles = await _db.ProgramProfiles.AsNoTracking().ToListAsync(cancellationToken);
        var rows = profiles
            .Select(profile => new AdminProgramRow(
                profile.ProgramCode,
                ProgramDisplayCatalog.GetName(profile.ProgramCode),
                profile.Description,
                profile.TypicalDuration,
                profile.CareerPaths,
                topCounts.GetValueOrDefault(profile.ProgramCode),
                SchoolOfferingCatalog.Get(profile.ProgramCode).Count,
                profile.UpdatedAtUtc))
            .Where(row => string.IsNullOrWhiteSpace(q) ||
                row.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                row.Code.Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(row => row.TopRecommendationCount)
            .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        const int pageSize = 10;
        var total = rows.Count;
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var pagedRows = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return View(new AdminProgramsPageModel(pagedRows, total, page, pageSize, pageCount, q, data.TotalStudents));
    }

    [HttpGet("/Admin/Programs/{code}/Edit")]
    public async Task<IActionResult> Edit(string code, CancellationToken cancellationToken)
    {
        var normalized = ProgramDisplayCatalog.Normalize(code);
        var profile = await _db.ProgramProfiles.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.ProgramCode == normalized, cancellationToken);
        var information = ProgramInformationCatalog.Get(normalized);

        ViewData["ActiveDashboardNav"] = "admin-programs";
        ViewData["Title"] = ProgramDisplayCatalog.GetName(normalized);
        return View(new AdminProgramForm
        {
            ProgramCode = normalized,
            Name = ProgramDisplayCatalog.GetName(normalized),
            Description = profile?.Description ?? information.MainFocus,
            TypicalDuration = profile?.TypicalDuration ?? information.TypicalDuration,
            CareerPaths = profile?.CareerPaths ?? string.Join(Environment.NewLine, information.CareerPaths),
            Institutions = SchoolOfferingCatalog.Get(normalized)
                .Select(offering => offering.School)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
        });
    }

    [HttpPost("/Admin/Programs/{code}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string code, AdminProgramForm form, CancellationToken cancellationToken)
    {
        var normalized = ProgramDisplayCatalog.Normalize(code);
        ViewData["ActiveDashboardNav"] = "admin-programs";
        ViewData["Title"] = ProgramDisplayCatalog.GetName(normalized);

        var profile = await _db.ProgramProfiles
            .FirstOrDefaultAsync(candidate => candidate.ProgramCode == normalized, cancellationToken);
        if (profile is null) return NotFound();
        if (!ModelState.IsValid)
        {
            form.ProgramCode = normalized;
            form.Name = ProgramDisplayCatalog.GetName(normalized);
            form.Institutions = SchoolOfferingCatalog.Get(normalized).Select(offering => offering.School).Distinct().ToList();
            return View(form);
        }

        profile.Description = form.Description?.Trim();
        profile.TypicalDuration = form.TypicalDuration?.Trim();
        profile.CareerPaths = form.CareerPaths?.Trim();
        profile.UpdatedAtUtc = DateTime.UtcNow;
        profile.UpdatedByUserId = int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var userId)
            ? userId
            : null;
        await _db.SaveChangesAsync(cancellationToken);

        await _log.LogAsync(AdminActivityLogModel.Program, "Program information updated",
            $"Descriptive information for {ProgramDisplayCatalog.GetName(normalized)} was updated.",
            "Program", normalized, cancellationToken: cancellationToken);

        TempData["AdminProgramSuccess"] = "The program description was saved.";
        return RedirectToAction(nameof(Index));
    }
}

public sealed class AdminProgramForm
{
    public string ProgramCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a short description.")]
    [StringLength(1200)]
    public string? Description { get; set; }

    [StringLength(60)]
    public string? TypicalDuration { get; set; }

    [StringLength(1600)]
    public string? CareerPaths { get; set; }

    public IReadOnlyList<string> Institutions { get; set; } = [];
}

public sealed record AdminProgramRow(
    string Code, string Name, string? Description, string? TypicalDuration, string? CareerPaths,
    int TopRecommendationCount, int OfferingCount, DateTime UpdatedAtUtc);

public sealed record AdminProgramsPageModel(
    IReadOnlyList<AdminProgramRow> Rows, int Total, int Page, int PageSize, int PageCount,
    string? Query, int TotalStudents);
