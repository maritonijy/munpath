using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Admin;
using MunPath.Services.Admin;
using MunPath.Services.Recommendation;

namespace MunPath.Controllers;

/// <summary>Participating-school directory and its assessment statistics.</summary>
[Authorize(Roles = "Admin")]
public sealed class AdminSchoolsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly AdminAnalyticsService _analytics;
    private readonly AdminActivityLogger _log;

    public AdminSchoolsController(ApplicationDbContext db, AdminAnalyticsService analytics, AdminActivityLogger log)
    {
        _db = db;
        _analytics = analytics;
        _log = log;
    }

    [HttpGet("/Admin/Schools")]
    public async Task<IActionResult> Index(string? q, string? status, string? type, int page = 1, CancellationToken cancellationToken = default)
    {
        ViewData["ActiveDashboardNav"] = "admin-schools";
        ViewData["Title"] = "School management";

        var query = _db.Schools.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(school => school.Name.Contains(term));
        }

        if (string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
            query = query.Where(school => school.IsActive);
        else if (string.Equals(status, "inactive", StringComparison.OrdinalIgnoreCase))
            query = query.Where(school => !school.IsActive);

        var schools = await query.OrderBy(school => school.Name).ToListAsync(cancellationToken);
        var programsBySchool = (await _db.SchoolProgramOfferings
                .AsNoTracking()
                .ToListAsync(cancellationToken))
            .GroupBy(offering => offering.SchoolId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group
                    .OrderBy(offering => ProgramDisplayCatalog.GetName(offering.ProgramCode), StringComparer.OrdinalIgnoreCase)
                    .Select(offering => ProgramDisplayCatalog.GetName(offering.ProgramCode))
                    .ToList());
        var data = await _analytics.LoadAsync(new AdminFilterState(), cancellationToken);
        var stats = data.Schools.ToDictionary(entry => entry.SchoolId);

        var rows = schools.Select(school =>
        {
            var stat = stats.GetValueOrDefault(school.Id);
            return new AdminSchoolRow(
                school.Id, school.Name, school.Sector, school.InstitutionType, school.Address, school.Website, school.IsActive,
                stat?.Students ?? 0, stat?.Assessments ?? 0, stat?.CompletedStudents ?? 0,
                stat?.CompletionRate ?? 0, stat?.TopProgram, stat?.TopProgramCount ?? 0,
                programsBySchool.GetValueOrDefault(school.Id, []), school.UpdatedAtUtc);
        }).ToList();

        var highSchoolCount = rows.Count(row => string.Equals(row.Type, SchoolTypeCatalog.HighSchool, StringComparison.OrdinalIgnoreCase));
        var collegeCount = rows.Count(row => string.Equals(row.Type, SchoolTypeCatalog.College, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(type) && !string.Equals(type, "all", StringComparison.OrdinalIgnoreCase))
        {
            rows = rows
                .Where(row => string.Equals(row.Type, type, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        const int pageSize = 10;
        var total = rows.Count;
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var pagedRows = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return View(new AdminSchoolsPageModel(pagedRows, total, page, pageSize, pageCount, q, status, type,
            highSchoolCount, collegeCount,
            rows.Count(row => row.IsActive), rows.Sum(row => row.Students), data.TotalAssessments));
    }

    [HttpGet("/Admin/Schools/Create")]
    public IActionResult Create()
    {
        ViewData["ActiveDashboardNav"] = "admin-schools";
        ViewData["Title"] = "Add school";
        return View(PopulateProgramOptions(new AdminSchoolForm()));
    }

    [HttpPost("/Admin/Schools/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminSchoolForm form, CancellationToken cancellationToken)
    {
        ViewData["ActiveDashboardNav"] = "admin-schools";
        ViewData["Title"] = "Add school";
        form.Name = form.Name?.Trim() ?? string.Empty;
        form.ProgramCodes = NormalizeProgramCodes(form.ProgramCodes);

        if (await _db.Schools.AnyAsync(school => school.Name.ToLower() == form.Name.ToLower(), cancellationToken))
        {
            ModelState.AddModelError(nameof(form.Name), "A school with this name already exists.");
        }

        if (!ModelState.IsValid) return View(PopulateProgramOptions(form));

        var school = new SchoolModel
        {
            Name = form.Name,
            Sector = form.Sector,
            InstitutionType = form.InstitutionType,
            Address = string.IsNullOrWhiteSpace(form.Address) ? null : form.Address.Trim(),
            Website = string.IsNullOrWhiteSpace(form.Website) ? null : form.Website.Trim(),
            IsActive = form.IsActive,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        _db.Schools.Add(school);
        await _db.SaveChangesAsync(cancellationToken);
        await ReplaceSchoolOfferingsAsync(school.Id, form.InstitutionType, form.ProgramCodes, cancellationToken);

        await _log.LogAsync(AdminActivityLogModel.Account, "School added",
            $"{school.Name} was added as a {school.Sector.ToLowerInvariant()} school.",
            "School", school.Id.ToString(), cancellationToken: cancellationToken);

        TempData["AdminSchoolSuccess"] = "The school was added to the directory.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Admin/Schools/{id:int}/Edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var school = await _db.Schools.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (school is null) return NotFound();

        ViewData["ActiveDashboardNav"] = "admin-schools";
        ViewData["Title"] = "Edit school";
        var publishedProfile = SchoolProfileCatalog.Get(school.Name);
        var selectedPrograms = await _db.SchoolProgramOfferings
            .AsNoTracking()
            .Where(offering => offering.SchoolId == school.Id)
            .Select(offering => offering.ProgramCode)
            .ToListAsync(cancellationToken);
        return View(PopulateProgramOptions(new AdminSchoolForm
        {
            Id = school.Id,
            Name = school.Name,
            Sector = school.Sector,
            InstitutionType = school.InstitutionType,
            ProgramCodes = selectedPrograms,
            Address = string.IsNullOrWhiteSpace(school.Address) ? publishedProfile?.Address : school.Address,
            Website = string.IsNullOrWhiteSpace(school.Website) ? publishedProfile?.Website : school.Website,
            IsActive = school.IsActive
        }));
    }

    [HttpPost("/Admin/Schools/{id:int}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminSchoolForm form, CancellationToken cancellationToken)
    {
        ViewData["ActiveDashboardNav"] = "admin-schools";
        ViewData["Title"] = "Edit school";
        var school = await _db.Schools.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (school is null) return NotFound();

        form.Id = id;
        form.Name = form.Name?.Trim() ?? string.Empty;
        form.ProgramCodes = NormalizeProgramCodes(form.ProgramCodes);
        if (await _db.Schools.AnyAsync(candidate => candidate.Id != id && candidate.Name.ToLower() == form.Name.ToLower(), cancellationToken))
        {
            ModelState.AddModelError(nameof(form.Name), "A school with this name already exists.");
        }

        if (!ModelState.IsValid) return View(PopulateProgramOptions(form));

        school.Name = form.Name;
        school.Sector = form.Sector;
        school.InstitutionType = form.InstitutionType;
        school.Address = string.IsNullOrWhiteSpace(form.Address) ? null : form.Address.Trim();
        school.Website = string.IsNullOrWhiteSpace(form.Website) ? null : form.Website.Trim();
        school.IsActive = form.IsActive;
        school.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        await ReplaceSchoolOfferingsAsync(school.Id, form.InstitutionType, form.ProgramCodes, cancellationToken);

        await _log.LogAsync(AdminActivityLogModel.Account, "School updated",
            $"{school.Name} was updated ({school.Sector}, {(school.IsActive ? "active" : "inactive")}).",
            "School", school.Id.ToString(), cancellationToken: cancellationToken);

        TempData["AdminSchoolSuccess"] = "The school information was saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Admin/Schools/{id:int}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id, bool active, CancellationToken cancellationToken)
    {
        var school = await _db.Schools.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (school is null) return NotFound();

        school.IsActive = active;
        school.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _log.LogAsync(AdminActivityLogModel.Account,
            active ? "School activated" : "School deactivated",
            $"{school.Name} was {(active ? "activated" : "deactivated")}.",
            "School", school.Id.ToString(), cancellationToken: cancellationToken);

        TempData["AdminSchoolSuccess"] = active
            ? "The school is active and appears in registration."
            : "The school is inactive and no longer offered at registration.";
        return RedirectToAction(nameof(Index));
    }

    private static AdminSchoolForm PopulateProgramOptions(AdminSchoolForm form)
    {
        form.ProgramOptions = ProgramDisplayCatalog.GetAll()
            .OrderBy(program => program.Value, StringComparer.OrdinalIgnoreCase)
            .Select(program => new AdminProgramOption(program.Key, program.Value))
            .ToList();
        return form;
    }

    private static List<string> NormalizeProgramCodes(IEnumerable<string>? codes)
    {
        var knownCodes = ProgramDisplayCatalog.GetAll()
            .Select(program => program.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return (codes ?? [])
            .Select(ProgramDisplayCatalog.Normalize)
            .Where(knownCodes.Contains)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task ReplaceSchoolOfferingsAsync(
        int schoolId,
        string institutionType,
        IEnumerable<string>? programCodes,
        CancellationToken cancellationToken)
    {
        var selected = string.Equals(institutionType, SchoolTypeCatalog.College, StringComparison.OrdinalIgnoreCase)
            ? NormalizeProgramCodes(programCodes).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existing = await _db.SchoolProgramOfferings
            .Where(offering => offering.SchoolId == schoolId)
            .ToListAsync(cancellationToken);

        _db.SchoolProgramOfferings.RemoveRange(existing.Where(offering => !selected.Contains(offering.ProgramCode)));
        var existingCodes = existing.Select(offering => offering.ProgramCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var code in selected.Where(code => !existingCodes.Contains(code)))
        {
            _db.SchoolProgramOfferings.Add(new SchoolProgramOfferingModel
            {
                SchoolId = schoolId,
                ProgramCode = code,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class AdminSchoolForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the school name.")]
    [StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose College or High school.")]
    [RegularExpression("^(College|High school)$", ErrorMessage = "Choose College or High school.")]
    public string InstitutionType { get; set; } = SchoolTypeCatalog.HighSchool;

    public List<string> ProgramCodes { get; set; } = [];

    public IReadOnlyList<AdminProgramOption> ProgramOptions { get; set; } = [];

    [Required(ErrorMessage = "Choose a sector.")]
    [RegularExpression("^(Public|Private|Other)$", ErrorMessage = "Choose Public, Private or Other.")]
    public string Sector { get; set; } = "Private";

    [StringLength(240)]
    public string? Address { get; set; }

    [StringLength(200)]
    [Url(ErrorMessage = "Enter a valid website address.")]
    public string? Website { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed record AdminProgramOption(string Code, string Name);

public sealed record AdminSchoolRow(
    int Id, string Name, string Sector, string Type, string? Address, string? Website, bool IsActive,
    int Students, int Assessments, int CompletedStudents, double CompletionRate,
    string? TopProgram, int TopProgramCount, IReadOnlyList<string> Programs, DateTime UpdatedAtUtc);

public sealed record AdminSchoolsPageModel(
    IReadOnlyList<AdminSchoolRow> Rows, int Total, int Page, int PageSize, int PageCount,
    string? Query, string? Status, string? Type,
    int HighSchools, int Colleges, int ActiveSchools, int TotalStudents, int TotalAssessments);
