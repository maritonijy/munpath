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
    private readonly AdminActivityLogger _log;

    public AdminProgramsController(ApplicationDbContext db, AdminActivityLogger log)
    {
        _db = db;
        _log = log;
    }

    [HttpGet("/Admin/Programs")]
    public async Task<IActionResult> Index(string? q, int page = 1, CancellationToken cancellationToken = default)
    {
        ViewData["ActiveDashboardNav"] = "admin-programs";
        ViewData["Title"] = "Program management";

        var studentIds = await _db.Users.AsNoTracking()
            .Where(user => user.RoleName == "Student")
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);
        var latestAssessmentRows = await _db.AssessmentHistory.AsNoTracking()
            .Where(item => studentIds.Contains(item.UserId))
            .Select(item => new { item.Id, item.UserId, item.CompletedAtUtc, item.RecommendationsJson })
            .ToListAsync(cancellationToken);
        var topCounts = latestAssessmentRows
            .GroupBy(item => item.UserId)
            .Select(group => group
                .OrderByDescending(item => item.CompletedAtUtc)
                .ThenByDescending(item => item.Id)
                .First())
            .Select(item => AdminAnalyticsService.DeserializeRecommendations(item.RecommendationsJson)
                .OrderByDescending(score => score.Score)
                .ThenBy(score => score.Program, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault()?.Program)
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .GroupBy(code => ProgramDisplayCatalog.Normalize(code!), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        var profiles = await _db.ProgramProfiles.AsNoTracking().ToListAsync(cancellationToken);
        var offeringCounts = await _db.SchoolProgramOfferings
            .AsNoTracking()
            .GroupBy(offering => offering.ProgramCode)
            .ToDictionaryAsync(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase, cancellationToken);
        var rows = profiles
            .Select(profile => new AdminProgramRow(
                profile.ProgramCode,
                ProgramDisplayCatalog.GetName(profile.ProgramCode),
                profile.Description,
                profile.TypicalDuration,
                profile.CareerPaths,
                topCounts.GetValueOrDefault(profile.ProgramCode),
                offeringCounts.GetValueOrDefault(profile.ProgramCode),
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

        return View(new AdminProgramsPageModel(pagedRows, total, page, pageSize, pageCount, q, studentIds.Count));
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
        var institutions = await _db.SchoolProgramOfferings
            .AsNoTracking()
            .Where(offering => offering.ProgramCode == normalized)
            .Include(offering => offering.School)
            .OrderBy(offering => offering.School!.Name)
            .Select(offering => string.IsNullOrWhiteSpace(offering.Detail)
                ? offering.School!.Name
                : $"{offering.School!.Name} — {offering.Detail}")
            .ToListAsync(cancellationToken);

        return View(new AdminProgramForm
        {
            ProgramCode = normalized,
            Name = ProgramDisplayCatalog.GetName(normalized),
            Description = profile?.Description ?? information.MainFocus,
            TypicalDuration = profile?.TypicalDuration ?? information.TypicalDuration,
            CareerPaths = profile?.CareerPaths ?? string.Join(Environment.NewLine, information.CareerPaths),
            Institutions = institutions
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
            form.Institutions = await _db.SchoolProgramOfferings
                .AsNoTracking()
                .Where(offering => offering.ProgramCode == normalized)
                .Include(offering => offering.School)
                .OrderBy(offering => offering.School!.Name)
                .Select(offering => string.IsNullOrWhiteSpace(offering.Detail)
                    ? offering.School!.Name
                    : $"{offering.School!.Name} — {offering.Detail}")
                .ToListAsync(cancellationToken);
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
