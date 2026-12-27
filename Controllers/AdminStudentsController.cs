using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Admin;
using MunPath.Services.Admin;

namespace MunPath.Controllers;

/// <summary>
/// Student directory. Administrators see the account, school and assessment state,
/// and can activate or deactivate an account. Student data is never edited here.
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class AdminStudentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly AdminRecordsService _records;
    private readonly AdminActivityLogger _log;

    public AdminStudentsController(ApplicationDbContext db, AdminRecordsService records, AdminActivityLogger log)
    {
        _db = db;
        _records = records;
        _log = log;
    }

    [HttpGet("/Admin/Students")]
    public async Task<IActionResult> Index(
        string? q, int? schoolId, string? strand, string? status,
        DateOnly? from, DateOnly? to, int page = 1, string sort = "name_asc",
        CancellationToken cancellationToken = default)
    {
        ViewData["ActiveDashboardNav"] = "admin-students";
        ViewData["Title"] = "Student management";

        const int pageSize = 10;
        page = Math.Max(1, page);
        var query = _db.Users.AsNoTracking().Where(user => user.RoleName == "Student");

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(user =>
                (user.FirstName + " " + user.LastName).Contains(term) || user.Email.Contains(term));
        }

        if (schoolId is > 0) query = query.Where(user => user.SchoolId == schoolId);
        if (!string.IsNullOrWhiteSpace(strand))
        {
            var value = strand;
            query = query.Where(user => _db.studentAcademicRecords
                .Any(record => record.UserId == user.Id &&
                    (record.Strand == value ||
                     (value == "GAS" && (record.Strand == null || record.Strand == "" || record.Strand == "UNSPECIFIED")))));
        }

        if (string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
            query = query.Where(user => user.IsActive);
        else if (string.Equals(status, "inactive", StringComparison.OrdinalIgnoreCase))
            query = query.Where(user => !user.IsActive);
        else if (string.Equals(status, "assessed", StringComparison.OrdinalIgnoreCase))
            query = query.Where(user => _db.AssessmentHistory.Any(item => item.UserId == user.Id));
        else if (string.Equals(status, "not-assessed", StringComparison.OrdinalIgnoreCase))
            query = query.Where(user => !_db.AssessmentHistory.Any(item => item.UserId == user.Id));

        if (from is DateOnly fromDate)
        {
            var fromUtc = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(user => user.CreatedAtUtc >= fromUtc);
        }

        if (to is DateOnly toDate)
        {
            var toUtc = toDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(user => user.CreatedAtUtc <= toUtc);
        }

        var total = await query.CountAsync(cancellationToken);
        var ordered = (sort ?? "name_asc") switch
        {
            "name_desc" => query.OrderByDescending(user => user.LastName).ThenByDescending(user => user.FirstName),
            "date_desc" => query.OrderByDescending(user => user.CreatedAtUtc),
            "date_asc" => query.OrderBy(user => user.CreatedAtUtc),
            "school" => query.OrderBy(user => user.School!.Name).ThenBy(user => user.LastName),
            _ => query.OrderBy(user => user.LastName).ThenBy(user => user.FirstName)
        };

        var users = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new
            {
                user.Id,
                user.FirstName,
                user.LastName,
                user.Email,
                user.IsActive,
                user.CreatedAtUtc,
                user.SchoolId,
                School = user.School != null ? user.School.Name : null
            })
            .ToListAsync(cancellationToken);

        var ids = users.Select(user => user.Id).ToList();
        var strandRows = await _db.studentAcademicRecords.AsNoTracking()
            .Where(record => ids.Contains(record.UserId))
            .Select(record => new { record.Id, record.UserId, record.Strand })
            .ToListAsync(cancellationToken);
        var strands = strandRows
            .GroupBy(record => record.UserId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(record => record.Id).First().Strand);

        var assessments = await _db.AssessmentHistory.AsNoTracking()
            .Where(item => ids.Contains(item.UserId))
            .Select(item => new { item.UserId, item.CompletedAtUtc, item.RecommendationsJson })
            .ToListAsync(cancellationToken);

        var model = new AdminStudentPageModel(
            users.Select(user =>
            {
                var latest = assessments
                    .Where(item => item.UserId == user.Id)
                    .OrderByDescending(item => item.CompletedAtUtc)
                    .FirstOrDefault();
                var top = latest is null
                    ? null
                    : AdminAnalyticsService.DeserializeRecommendations(latest.RecommendationsJson)
                        .OrderByDescending(score => score.Score)
                        .FirstOrDefault();
                return new AdminStudentListRow(
                    user.Id,
                    $"{user.FirstName} {user.LastName}".Trim(),
                    user.Email,
                    user.SchoolId,
                    user.School,
                    AdminAnalyticsService.NormalizeStrand(strands.GetValueOrDefault(user.Id)),
                    user.CreatedAtUtc,
                    user.IsActive,
                    assessments.Count(item => item.UserId == user.Id),
                    latest?.CompletedAtUtc,
                    top is null ? null : MunPath.Services.Recommendation.ProgramDisplayCatalog.GetName(top.Program));
            }).ToList(),
            total,
            page,
            pageSize,
            (int)Math.Ceiling(total / (double)pageSize),
            await SchoolOptionsAsync(cancellationToken),
            q, schoolId, strand, status, from, to, sort);

        return View(model);
    }

    [HttpGet("/Admin/Students/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var profile = await _records.GetStudentAsync(id, cancellationToken);
        if (profile is null) return NotFound();

        ViewData["ActiveDashboardNav"] = "admin-students";
        ViewData["Title"] = profile.Name;
        return View(new AdminStudentDetailsModel(profile, await SchoolOptionsAsync(cancellationToken)));
    }

    [HttpPost("/Admin/Students/{id:int}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool active, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.RoleName == "Student", cancellationToken);
        if (user is null) return NotFound();

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentId) && currentId == id)
        {
            TempData["AdminStudentError"] = "You cannot change your own account status here.";
            return RedirectToAction(nameof(Details), new { id });
        }

        user.IsActive = active;
        await _db.SaveChangesAsync(cancellationToken);

        await _log.LogAsync(
            AdminActivityLogModel.Account,
            active ? "Student account activated" : "Student account deactivated",
            $"{user.FirstName} {user.LastName} ({user.Email}) was {(active ? "activated" : "deactivated")}.",
            "User", user.Id.ToString(),
            cancellationToken: cancellationToken);

        TempData["AdminStudentSuccess"] = active
            ? "The student account is active again."
            : "The student account is deactivated and can no longer sign in.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/Admin/Students/{id:int}/school")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSchool(int id, int? schoolId, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.RoleName == "Student", cancellationToken);
        if (user is null) return NotFound();

        var school = schoolId is int value
            ? await _db.Schools.FirstOrDefaultAsync(candidate => candidate.Id == value, cancellationToken)
            : null;
        if (schoolId.HasValue && school is null) return BadRequest();

        user.SchoolId = school?.Id;
        await _db.SaveChangesAsync(cancellationToken);

        await _log.LogAsync(
            AdminActivityLogModel.Account,
            "Student school updated",
            $"{user.FirstName} {user.LastName} was linked to {school?.Name ?? "no school"}.",
            "User", user.Id.ToString(),
            cancellationToken: cancellationToken);

        TempData["AdminStudentSuccess"] = "The student's school was updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IReadOnlyList<AdminSchoolOption>> SchoolOptionsAsync(CancellationToken cancellationToken) =>
        await _db.Schools.AsNoTracking()
            .OrderBy(school => school.Name)
            .Select(school => new AdminSchoolOption(school.Id, school.Name, school.Sector, school.IsActive))
            .ToListAsync(cancellationToken);
}

public sealed record AdminStudentListRow(
    int Id, string Name, string Email, int? SchoolId, string? School, string? Strand,
    DateTime RegisteredAtUtc, bool IsActive, int AssessmentCount, DateTime? LastAssessmentUtc, string? TopProgram);

public sealed record AdminStudentPageModel(
    IReadOnlyList<AdminStudentListRow> Rows, int Total, int Page, int PageSize, int PageCount,
    IReadOnlyList<AdminSchoolOption> Schools, string? Query, int? SchoolId, string? Strand,
    string? Status, DateOnly? From, DateOnly? To, string Sort);

public sealed record AdminStudentDetailsModel(AdminStudentProfile Profile, IReadOnlyList<AdminSchoolOption> Schools);
