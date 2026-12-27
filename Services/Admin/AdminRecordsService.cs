using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.DTOs.Recommendation;
using MunPath.Models.Recommendation;
using MunPath.Services.Recommendation;

namespace MunPath.Services.Admin;

public sealed record AdminRecordFilter(
    string? Search = null,
    int? SchoolId = null,
    string? Strand = null,
    string? ProgramCode = null,
    DateOnly? From = null,
    DateOnly? To = null,
    int Page = 1,
    int PageSize = 10,
    string Sort = "date_desc");

public sealed record AdminRecordRow(
    int Id,
    int StudentId,
    string Student,
    string Email,
    string? School,
    string? Strand,
    DateTime CompletedAtUtc,
    string? TopProgram,
    double? TopConfidence,
    double? AcademicPercent);

public sealed record AdminRecordPage(
    IReadOnlyList<AdminRecordRow> Rows,
    int Total,
    int Page,
    int PageSize,
    int PageCount);

public sealed record AdminAnswerLine(string Section, string Name, int Score, int Maximum, double Percent);

public sealed record AdminRecommendationLine(string Program, string Code, double Score, double Percent);

public sealed record AdminRecordDetail(
    int Id,
    int StudentId,
    string Student,
    string Email,
    string? School,
    string? Strand,
    DateTime CompletedAtUtc,
    string AssessmentType,
    IReadOnlyDictionary<string, int> InterestProfile,
    IReadOnlyList<AdminAnswerLine> AcademicAnswers,
    IReadOnlyList<AdminAnswerLine> InterestAnswers,
    IReadOnlyList<AdminAnswerLine> SkillAnswers,
    double? AcademicPercent,
    double? SkillsPercent,
    IReadOnlyList<AdminRecommendationLine> Recommendations,
    IReadOnlyList<AdminRecordRow> History,
    int? EarlierAssessmentId,
    int? LaterAssessmentId);

public sealed record AdminStudentProfile(
    int Id,
    string Name,
    string Email,
    bool EmailVerified,
    bool IsActive,
    string? School,
    int? SchoolId,
    string? Strand,
    DateTime RegisteredAtUtc,
    int AssessmentCount,
    DateTime? LastAssessmentUtc,
    string? TopProgram,
    double? AcademicPercent,
    IReadOnlyList<AdminRecordRow> Assessments);

/// <summary>
/// Queries over saved assessment snapshots and student accounts for the admin
/// records and profile pages. Nothing is recalculated from the current model: the
/// stored answers and the stored recommendation snapshot are the source of truth.
/// </summary>
public sealed class AdminRecordsService
{
    private readonly ApplicationDbContext _db;

    public AdminRecordsService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<AdminRecordPage> SearchAsync(AdminRecordFilter filter, CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(filter.PageSize, 10, 100);
        var query = _db.AssessmentHistory.AsNoTracking()
            .Where(item => _db.Users.Any(user => user.Id == item.UserId && user.RoleName == "Student"));

        if (filter.From is DateOnly from)
        {
            var fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(item => item.CompletedAtUtc >= fromUtc);
        }

        if (filter.To is DateOnly to)
        {
            var toUtc = to.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(item => item.CompletedAtUtc <= toUtc);
        }

        if (filter.SchoolId is int schoolId)
        {
            query = query.Where(item => _db.Users.Any(user => user.Id == item.UserId && user.SchoolId == schoolId));
        }

        if (!string.IsNullOrWhiteSpace(filter.Strand))
        {
            var strand = filter.Strand;
            query = query.Where(item => _db.studentAcademicRecords
                .Any(record => record.UserId == item.UserId &&
                    (record.Strand == strand ||
                     (strand == "GAS" && (record.Strand == null || record.Strand == "" || record.Strand == "UNSPECIFIED")))));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(item => _db.Users.Any(user =>
                user.Id == item.UserId &&
                ((user.FirstName + " " + user.LastName).Contains(term) || user.Email.Contains(term))));
        }

        var programCode = string.IsNullOrWhiteSpace(filter.ProgramCode)
            ? null
            : ProgramDisplayCatalog.Normalize(filter.ProgramCode);

        var total = await query.CountAsync(cancellationToken);
        var ordered = (filter.Sort ?? "date_desc") switch
        {
            "date_asc" => query.OrderBy(item => item.CompletedAtUtc),
            _ => query.OrderByDescending(item => item.CompletedAtUtc)
        };

        var raw = await ordered
            .Skip((Math.Max(filter.Page, 1) - 1) * pageSize)
            .Take(pageSize)
            .Select(item => new { item.Id, item.UserId, item.CompletedAtUtc, item.AnswersJson, item.RecommendationsJson, item.AssessmentType })
            .ToListAsync(cancellationToken);

        var names = await LoadStudentLookupsAsync(raw.Select(item => item.UserId).Distinct(), cancellationToken);
        var rows = raw.Select(item =>
        {
            var recommendations = AdminAnalyticsService.DeserializeRecommendations(item.RecommendationsJson)
                .OrderByDescending(score => score.Score)
                .ToList();
            var top = recommendations.FirstOrDefault();
            var answers = AdminAnalyticsService.DeserializeAnswers(item.AnswersJson);
            var lookup = names.GetValueOrDefault(item.UserId);
            return new AdminRecordRow(
                item.Id,
                item.UserId,
                lookup?.Name ?? "Unknown student",
                lookup?.Email ?? string.Empty,
                lookup?.School,
                lookup?.Strand,
                item.CompletedAtUtc,
                top is null ? null : ProgramDisplayCatalog.GetName(top.Program),
                top?.Score,
                answers is null ? null : Math.Round(AdminAnalyticsService.OverallAcademic(answers), 1));
        }).ToList();

        if (programCode is not null)
        {
            rows = rows
                .Where(row => row.TopProgram is not null &&
                    string.Equals(ProgramDisplayCatalog.Normalize(row.TopProgram), programCode, StringComparison.OrdinalIgnoreCase))
                .ToList();
            total = rows.Count;
        }

        return new AdminRecordPage(rows, total, Math.Max(filter.Page, 1), pageSize,
            (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<IReadOnlyList<AdminRecordRow>> LoadLatestPerStudentAsync(AdminRecordFilter filter, CancellationToken cancellationToken = default)
    {
        var all = await SearchAsync(filter with { Page = 1, PageSize = 100 }, cancellationToken);
        return all.Rows
            .GroupBy(row => row.StudentId)
            .Select(group => group.OrderByDescending(row => row.CompletedAtUtc).First())
            .OrderBy(row => row.Student, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<AdminRecordDetail?> GetRecordAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await _db.AssessmentHistory.AsNoTracking()
            .FirstOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (item is null) return null;

        var lookup = (await LoadStudentLookupsAsync([item.UserId], cancellationToken)).GetValueOrDefault(item.UserId);
        var answers = AdminAnalyticsService.DeserializeAnswers(item.AnswersJson);
        var recommendations = AdminAnalyticsService.DeserializeRecommendations(item.RecommendationsJson)
            .OrderByDescending(score => score.Score)
            .Select(score => new AdminRecommendationLine(
                ProgramDisplayCatalog.GetName(score.Program),
                ProgramDisplayCatalog.Normalize(score.Program),
                score.Score,
                score.Score * 100))
            .ToList();

        var academic = answers is null ? [] : AcademicLines(answers);
        var interest = answers is null ? [] : InterestLines(answers);
        var skills = answers is null ? [] : SkillLines(answers);
        var academicPercent = academic.Count == 0 ? (double?)null : Math.Round(academic.Average(line => line.Percent), 1);
        var skillsPercent = skills.Count == 0 ? (double?)null : Math.Round(skills.Average(line => line.Percent), 1);

        var history = await _db.AssessmentHistory.AsNoTracking()
            .Where(row => row.UserId == item.UserId)
            .OrderByDescending(row => row.CompletedAtUtc)
            .Select(row => new { row.Id, row.CompletedAtUtc, row.AnswersJson, row.RecommendationsJson })
            .ToListAsync(cancellationToken);

        var historyRows = history.Select(row =>
        {
            var top = AdminAnalyticsService.DeserializeRecommendations(row.RecommendationsJson)
                .OrderByDescending(score => score.Score).FirstOrDefault();
            var request = AdminAnalyticsService.DeserializeAnswers(row.AnswersJson);
            return new AdminRecordRow(
                row.Id, item.UserId, lookup?.Name ?? "Unknown student", lookup?.Email ?? string.Empty,
                lookup?.School, lookup?.Strand, row.CompletedAtUtc,
                top is null ? null : ProgramDisplayCatalog.GetName(top.Program),
                top?.Score,
                request is null ? null : Math.Round(AdminAnalyticsService.OverallAcademic(request), 1));
        }).ToList();

        var ordered = historyRows.OrderBy(row => row.CompletedAtUtc).ToList();
        var index = ordered.FindIndex(row => row.Id == item.Id);
        int? earlier = index > 0 ? ordered[index - 1].Id : null;
        int? later = index >= 0 && index < ordered.Count - 1 ? ordered[index + 1].Id : null;

        return new AdminRecordDetail(
            item.Id, item.UserId, lookup?.Name ?? "Unknown student", lookup?.Email ?? string.Empty,
            lookup?.School, lookup?.Strand, item.CompletedAtUtc, item.AssessmentType,
            JsonSerializer.Deserialize<Dictionary<string, int>>(item.InterestProfileJson) ?? [],
            academic, interest, skills, academicPercent, skillsPercent, recommendations,
            historyRows, earlier, later);
    }

    public async Task<AdminStudentProfile?> GetStudentAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users.AsNoTracking()
            .Where(candidate => candidate.Id == id && candidate.RoleName == "Student")
            .Select(candidate => new
            {
                candidate.Id,
                candidate.FirstName,
                candidate.LastName,
                candidate.Email,
                candidate.EmailVerified,
                candidate.IsActive,
                candidate.SchoolId,
                School = candidate.School != null ? candidate.School.Name : null,
                candidate.CreatedAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (user is null) return null;

        var strand = await _db.studentAcademicRecords.AsNoTracking()
            .Where(record => record.UserId == id)
            .Select(record => record.Strand)
            .FirstOrDefaultAsync(cancellationToken);
        strand = AdminAnalyticsService.NormalizeStrand(strand);

        var rows = await _db.AssessmentHistory.AsNoTracking()
            .Where(item => item.UserId == id)
            .OrderByDescending(item => item.CompletedAtUtc)
            .Select(item => new { item.Id, item.CompletedAtUtc, item.AnswersJson, item.RecommendationsJson })
            .ToListAsync(cancellationToken);

        var name = $"{user.FirstName} {user.LastName}".Trim();
        var assessments = rows.Select(row =>
        {
            var top = AdminAnalyticsService.DeserializeRecommendations(row.RecommendationsJson)
                .OrderByDescending(score => score.Score).FirstOrDefault();
            var request = AdminAnalyticsService.DeserializeAnswers(row.AnswersJson);
            return new AdminRecordRow(
                row.Id, user.Id, name, user.Email, user.School, strand, row.CompletedAtUtc,
                top is null ? null : ProgramDisplayCatalog.GetName(top.Program),
                top?.Score,
                request is null ? null : Math.Round(AdminAnalyticsService.OverallAcademic(request), 1));
        }).ToList();

        return new AdminStudentProfile(
            user.Id, name, user.Email, user.EmailVerified, user.IsActive, user.School, user.SchoolId,
            strand, user.CreatedAtUtc, assessments.Count,
            assessments.FirstOrDefault()?.CompletedAtUtc,
            assessments.FirstOrDefault()?.TopProgram,
            assessments.FirstOrDefault()?.AcademicPercent,
            assessments);
    }

    public static IReadOnlyList<AdminAnswerLine> AcademicLines(RecommendationRequestDto request) =>
    [
        new("Subject knowledge", "Mathematics", request.ScoreMath, 2, request.ScoreMath * 100d / 2),
        new("Subject knowledge", "Science", request.ScoreScience, 2, request.ScoreScience * 100d / 2),
        new("Subject knowledge", "English", request.ScoreEnglish, 2, request.ScoreEnglish * 100d / 2),
        new("Subject knowledge", "Filipino", request.ScoreFilipino, 2, request.ScoreFilipino * 100d / 2),
        new("Subject knowledge", "Social sciences", request.ScoreSocialSci, 2, request.ScoreSocialSci * 100d / 2),
        new("Subject knowledge", "Hardware", request.ScoreHardware, 2, request.ScoreHardware * 100d / 2),
        new("Subject knowledge", "Software", request.ScoreSoftware, 2, request.ScoreSoftware * 100d / 2),
        new("Subject knowledge", "Accounting", request.ScoreAccounting, 2, request.ScoreAccounting * 100d / 2)
    ];

    public static IReadOnlyList<AdminAnswerLine> InterestLines(RecommendationRequestDto request) =>
    [
        new("Interest ratings", "Hands-on", request.IntHandsOn, 5, (request.IntHandsOn - 1) * 25d),
        new("Interest ratings", "Research", request.IntResearch, 5, (request.IntResearch - 1) * 25d),
        new("Interest ratings", "Creative", request.IntCreative, 5, (request.IntCreative - 1) * 25d),
        new("Interest ratings", "Helping", request.IntHelping, 5, (request.IntHelping - 1) * 25d),
        new("Interest ratings", "Business", request.IntBusiness, 5, (request.IntBusiness - 1) * 25d),
        new("Interest ratings", "Organized", request.IntOrganized, 5, (request.IntOrganized - 1) * 25d),
        new("Interest ratings", "Law", request.IntLaw, 5, (request.IntLaw - 1) * 25d),
        new("Interest ratings", "Civic", request.IntCivic, 5, (request.IntCivic - 1) * 25d),
        new("Interest ratings", "Technology", request.IntTech, 5, (request.IntTech - 1) * 25d),
        new("Interest ratings", "Mind", request.IntMind, 5, (request.IntMind - 1) * 25d)
    ];

    public static IReadOnlyList<AdminAnswerLine> SkillLines(RecommendationRequestDto request) =>
    [
        new("Skills", "Problem solving", request.SkillProblemSolving, 5, (request.SkillProblemSolving - 1) * 25d),
        new("Skills", "Communication", request.SkillCommunication, 5, (request.SkillCommunication - 1) * 25d),
        new("Skills", "Creativity", request.SkillCreativity, 5, (request.SkillCreativity - 1) * 25d),
        new("Skills", "Leadership", request.SkillLeadership, 5, (request.SkillLeadership - 1) * 25d),
        new("Skills", "Numeracy", request.SkillNumeracy, 5, (request.SkillNumeracy - 1) * 25d),
        new("Skills", "Caring", request.SkillCaring, 5, (request.SkillCaring - 1) * 25d)
    ];

    private async Task<Dictionary<int, StudentLookup>> LoadStudentLookupsAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var idList = ids.ToList();
        if (idList.Count == 0) return [];

        var users = await _db.Users.AsNoTracking()
            .Where(user => idList.Contains(user.Id))
            .Select(user => new
            {
                user.Id,
                user.FirstName,
                user.LastName,
                user.Email,
                School = user.School != null ? user.School.Name : null
            })
            .ToListAsync(cancellationToken);

        var strands = await _db.studentAcademicRecords.AsNoTracking()
            .Where(record => idList.Contains(record.UserId))
            .Select(record => new { record.UserId, record.Strand })
            .ToListAsync(cancellationToken);

        return users.ToDictionary(
            user => user.Id,
            user => new StudentLookup(
                $"{user.FirstName} {user.LastName}".Trim(),
                user.Email,
                user.School,
                AdminAnalyticsService.NormalizeStrand(
                    strands.FirstOrDefault(entry => entry.UserId == user.Id)?.Strand)));
    }

    private sealed record StudentLookup(string Name, string Email, string? School, string? Strand);
}
