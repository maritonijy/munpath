using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.DTOs.Recommendation;
using MunPath.Models.Recommendation;
using MunPath.Services.Recommendation;

namespace MunPath.Services.Admin;

/// <summary>
/// The dashboard filter. Every value is optional; an empty filter means "all records".
/// </summary>
public sealed record AdminFilterState(
    int? SchoolId = null,
    string? Strand = null,
    string? ProgramCode = null,
    DateOnly? From = null,
    DateOnly? To = null)
{
    public bool HasAny =>
        SchoolId.HasValue || !string.IsNullOrWhiteSpace(Strand) ||
        !string.IsNullOrWhiteSpace(ProgramCode) || From.HasValue || To.HasValue;
}

public sealed record AdminSchoolOption(int Id, string Name, string Sector, bool IsActive);

public sealed record AdminLabelCount(string Label, string? Code, int Count);

public sealed record AdminMonthPoint(string Label, int Count);

public sealed record AdminSchoolSummary(
    int SchoolId,
    string School,
    string Sector,
    int Students,
    int Assessments,
    int CompletedStudents,
    double CompletionRate,
    string? TopProgram,
    int TopProgramCount);

public sealed record AdminSchoolStrandCount(
    int SchoolId,
    string School,
    string Strand,
    int Students,
    int CompletedStudents);

public sealed record AdminProgramRankShare(string Program, int Rank1, int Rank2, int Rank3);

public sealed record AdminSchoolTopProgram(int SchoolId, string School, string Program, int Count, int Students);

public sealed record AdminSubjectAverage(string Subject, double? AveragePercent, int SampleSize);

public sealed record AdminSchoolAcademic(
    int SchoolId,
    string School,
    int AcademicRecords,
    double? AveragePercent,
    IReadOnlyList<AdminSubjectAverage> Subjects);

public sealed record AdminProgramAcademic(
    string Program,
    int AcademicRecords,
    double? AveragePercent,
    int TopRecommendationCount);

public sealed record AdminSchoolProgramCount(int SchoolId, string School, int Students, int TopProgramCount);

public sealed record AdminActivityItem(
    string Category,
    string Action,
    string Description,
    string Actor,
    DateTime CreatedAtUtc);

/// <summary>
/// Everything the analytics pages render. Counts always describe the very same
/// filtered population; sample sizes travel with every average so small groups are
/// never presented as population-wide conclusions.
/// </summary>
public sealed record AdminDashboardData(
    AdminFilterState Filter,
    string FilterSummary,
    IReadOnlyList<AdminSchoolOption> SchoolOptions,
    IReadOnlyList<AdminLabelCount> ProgramOptions,
    int TotalStudents,
    int StudentsWithAssessment,
    int StudentsWithoutSchool,
    int TotalAssessments,
    int ParticipatingSchools,
    int TotalPrograms,
    int RecentSubmissions,
    IReadOnlyList<AdminSchoolSummary> Schools,
    IReadOnlyList<AdminSchoolStrandCount> SchoolStrandCounts,
    IReadOnlyList<AdminMonthPoint> RegistrationTrend,
    IReadOnlyList<AdminLabelCount> StrandDistribution,
    IReadOnlyList<AdminLabelCount> TopPrograms,
    IReadOnlyList<AdminProgramRankShare> TopThreeDistribution,
    IReadOnlyList<AdminSchoolTopProgram> SchoolTopPrograms,
    IReadOnlyList<AdminSchoolProgramCount> SelectedProgramSchools,
    IReadOnlyList<AdminSubjectAverage> SubjectAverages,
    IReadOnlyList<AdminSchoolAcademic> SchoolAcademics,
    IReadOnlyList<AdminProgramAcademic> ProgramAcademics,
    IReadOnlyList<AdminActivityItem> RecentActivity,
    string? SelectedProgramName);

/// <summary>
/// Read-only aggregation over the operational tables. Academic scores come from the
/// stored subject answers; program figures come from the stored recommendation
/// snapshot. Confidence scores are never treated as academic performance or as a
/// student's stated preference.
/// </summary>
public sealed class AdminAnalyticsService
{
    private static readonly (string Subject, Func<RecommendationRequestDto, int> Score)[] Subjects =
    [
        ("Mathematics", r => r.ScoreMath),
        ("Science", r => r.ScoreScience),
        ("English", r => r.ScoreEnglish),
        ("Filipino", r => r.ScoreFilipino),
        ("Social sciences", r => r.ScoreSocialSci),
        ("Hardware", r => r.ScoreHardware),
        ("Software", r => r.ScoreSoftware),
        ("Accounting", r => r.ScoreAccounting)
    ];

    private readonly ApplicationDbContext _db;

    public AdminAnalyticsService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AdminSchoolOption>> GetSchoolOptionsAsync(CancellationToken cancellationToken = default) =>
        await _db.Schools.AsNoTracking()
            .OrderBy(school => school.Name)
            .Select(school => new AdminSchoolOption(school.Id, school.Name, school.Sector, school.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AdminLabelCount>> GetProgramOptionsAsync(CancellationToken cancellationToken = default)
    {
        var codes = await _db.ProgramProfiles.AsNoTracking()
            .Select(profile => profile.ProgramCode)
            .ToListAsync(cancellationToken);

        if (codes.Count > 0)
        {
            return codes
                .Select(code => new AdminLabelCount(ProgramDisplayCatalog.GetName(code), code, 0))
                .OrderBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        return ProgramDisplayCatalog.GetAll()
            .Select(program => new AdminLabelCount(program.Value, program.Key, 0))
            .ToList();
    }

    public async Task<AdminDashboardData> LoadAsync(AdminFilterState filter, CancellationToken cancellationToken = default)
    {
        var schoolOptions = await GetSchoolOptionsAsync(cancellationToken);
        var programOptions = await GetProgramOptionsAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var fromUtc = filter.From?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = filter.To?.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        var recentCutoff = now.AddDays(-30);

        var studentQuery = _db.Users.AsNoTracking()
            .Where(user => user.RoleName == "Student");

        if (filter.SchoolId is int schoolId)
        {
            studentQuery = studentQuery.Where(user => user.SchoolId == schoolId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Strand))
        {
            var strand = filter.Strand;
            studentQuery = studentQuery.Where(user =>
                _db.studentAcademicRecords.Any(record => record.UserId == user.Id &&
                    (record.Strand == strand ||
                     (strand == "GAS" && (record.Strand == null || record.Strand == "" || record.Strand == "UNSPECIFIED")))));
        }

        var students = await studentQuery
            .Select(user => new StudentRow(
                user.Id,
                user.FirstName,
                user.LastName,
                user.Email,
                user.SchoolId,
                user.School != null ? user.School.Name : null,
                user.CreatedAtUtc,
                user.IsActive))
            .ToListAsync(cancellationToken);

        var studentIds = students.Select(student => student.Id).ToHashSet();

        var strandRows = await _db.studentAcademicRecords.AsNoTracking()
            .Where(record => record.Strand != null && studentIds.Contains(record.UserId))
            .Select(record => new { record.Id, record.UserId, record.Strand })
            .ToListAsync(cancellationToken);
        var strandByUser = strandRows
            .GroupBy(record => record.UserId)
            .ToDictionary(
                group => group.Key,
                group => NormalizeStrand(group.OrderByDescending(record => record.Id).First().Strand));

        // The dashboard only ever reports a student's latest assessment, so read one
        // row per student rather than every assessment they have ever submitted.
        // Together with the per-student counts below, the cost of this page grows
        // with the number of students, not with the number of retakes.
        IQueryable<AssessmentHistoryModel> AssessmentScope()
        {
            var scope = _db.AssessmentHistory.AsNoTracking()
                .Where(item => studentIds.Contains(item.UserId));

            if (fromUtc is not null)
            {
                scope = scope.Where(item => item.CompletedAtUtc >= fromUtc);
            }

            if (toUtc is not null)
            {
                scope = scope.Where(item => item.CompletedAtUtc <= toUtc);
            }

            return scope;
        }

        var assessmentScope = AssessmentScope();

        var latestRows = await assessmentScope
            .GroupBy(item => item.UserId)
            .Select(group => group
                .OrderByDescending(item => item.CompletedAtUtc)
                .ThenByDescending(item => item.Id)
                .Select(item => new
                {
                    item.Id,
                    item.UserId,
                    item.CompletedAtUtc,
                    item.AnswersJson,
                    item.RecommendationsJson
                })
                .FirstOrDefault())
            .ToListAsync(cancellationToken);

        var latestAssessments = latestRows
            .Where(item => item is not null)
            .Select(item => new AssessmentRow(
                item!.Id,
                item.UserId,
                item.CompletedAtUtc,
                item.AnswersJson,
                item.RecommendationsJson))
            .ToList();

        // One grouped scan returns both each student's total and how many of those
        // submissions happened in the recent window.
        var assessmentTallies = await assessmentScope
            .GroupBy(item => item.UserId)
            .Select(group => new
            {
                UserId = group.Key,
                Count = group.Count(),
                Recent = group.Count(item => item.CompletedAtUtc >= recentCutoff)
            })
            .ToDictionaryAsync(item => item.UserId, item => item, cancellationToken);

        var selectedProgram = string.IsNullOrWhiteSpace(filter.ProgramCode)
            ? null
            : ProgramDisplayCatalog.Normalize(filter.ProgramCode);

        // Decode each student's latest answers and recommendation snapshot once and
        // reuse the result for every table, chart and average on the page.
        var latestByUser = latestAssessments.ToDictionary(item => item.UserId);
        var answersByUser = latestByUser.ToDictionary(
            pair => pair.Key,
            pair => DeserializeAnswers(pair.Value.AnswersJson));
        var rankedByUser = latestByUser.ToDictionary(
            pair => pair.Key,
            pair => RankedPrograms(pair.Value));
        var topProgramByUser = rankedByUser.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.FirstOrDefault());

        if (selectedProgram is not null)
        {
            var included = topProgramByUser
                .Where(pair => string.Equals(pair.Value, selectedProgram, StringComparison.OrdinalIgnoreCase))
                .Select(pair => pair.Key)
                .ToHashSet();
            students = students.Where(student => included.Contains(student.Id)).ToList();
            studentIds = students.Select(student => student.Id).ToHashSet();
            latestByUser = Restrict(included, latestByUser);
            answersByUser = Restrict(included, answersByUser);
            rankedByUser = Restrict(included, rankedByUser);
            topProgramByUser = Restrict(included, topProgramByUser);
            assessmentTallies = Restrict(included, assessmentTallies);
        }

        var assessmentsByUser = assessmentTallies.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.Count);
        var recentSubmissionCount = assessmentTallies.Values.Sum(item => item.Recent);

        var schoolById = schoolOptions.ToDictionary(school => school.Id);

        static Dictionary<int, TValue> Restrict<TValue>(
            HashSet<int> included,
            Dictionary<int, TValue> source) =>
            source
                .Where(pair => included.Contains(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value);

        var perSchool = students
            .GroupBy(student => student.SchoolId)
            .Select(group =>
            {
                var members = group.ToList();
                var schoolName = group.Key is int id && schoolById.TryGetValue(id, out var option)
                    ? option.Name
                    : "No school recorded";
                var sector = group.Key is int sid && schoolById.TryGetValue(sid, out var s) ? s.Sector : "Unknown";
                var completed = members.Count(student => assessmentsByUser.ContainsKey(student.Id));
                var topProgram = members
                    .Select(student => topProgramByUser.GetValueOrDefault(student.Id))
                    .Where(code => !string.IsNullOrWhiteSpace(code))
                    .GroupBy(code => code!, StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(entry => entry.Count())
                    .ThenBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase)
                    .FirstOrDefault();

                return new AdminSchoolSummary(
                    group.Key ?? 0,
                    schoolName,
                    sector,
                    members.Count,
                    members.Sum(student => assessmentsByUser.GetValueOrDefault(student.Id)),
                    completed,
                    members.Count == 0 ? 0 : Math.Round(completed * 100d / members.Count, 1),
                    topProgram is null ? null : ProgramDisplayCatalog.GetName(topProgram.Key),
                    topProgram?.Count() ?? 0);
            })
            .OrderByDescending(entry => entry.Students)
            .ThenBy(entry => entry.School, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var schoolStrandCounts = students
            .Select(student =>
            {
                var schoolId = student.SchoolId ?? 0;
                var schoolName = schoolId > 0 && schoolById.TryGetValue(schoolId, out var school)
                    ? school.Name
                    : "No school recorded";
                var strand = strandByUser.GetValueOrDefault(student.Id) ?? "GAS";
                return new
                {
                    SchoolId = schoolId,
                    School = schoolName,
                    Strand = strand,
                    Completed = assessmentsByUser.ContainsKey(student.Id)
                };
            })
            .GroupBy(item => new { item.SchoolId, item.School, item.Strand })
            .Select(group => new AdminSchoolStrandCount(
                group.Key.SchoolId,
                group.Key.School,
                group.Key.Strand,
                group.Count(),
                group.Count(item => item.Completed)))
            .OrderBy(item => item.School, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Strand, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var registrationTrend = students
            .Where(student => student.CreatedAtUtc.Year > 2000 && student.CreatedAtUtc >= now.AddMonths(-11))
            .GroupBy(student => new { student.CreatedAtUtc.Year, student.CreatedAtUtc.Month })
            .OrderBy(group => group.Key.Year).ThenBy(group => group.Key.Month)
            .Select(group => new AdminMonthPoint(
                new DateTime(group.Key.Year, group.Key.Month, 1).ToString("MMM yyyy", CultureInfo.InvariantCulture),
                group.Count()))
            .ToList();

        var strandDistribution = students
            .Select(student => strandByUser.GetValueOrDefault(student.Id) ?? "GAS")
            .GroupBy(strand => strand, StringComparer.OrdinalIgnoreCase)
            .Select(group => new AdminLabelCount(group.Key, null, group.Count()))
            .OrderByDescending(item => item.Count)
            .ToList();

        var topPrograms = topProgramByUser.Values
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .GroupBy(code => ProgramDisplayCatalog.Normalize(code!), StringComparer.OrdinalIgnoreCase)
            .Select(group => new AdminLabelCount(
                ProgramDisplayCatalog.GetName(group.Key),
                group.Key,
                group.Count()))
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var ranks = rankedByUser.Values
            .ToList();
        var rankShares = ranks
            .SelectMany(ranked => ranked.Select((code, index) => new { code, rank = index + 1 }))
            .Where(item => item.rank <= 3)
            .GroupBy(item => ProgramDisplayCatalog.Normalize(item.code), StringComparer.OrdinalIgnoreCase)
            .Select(group => new AdminProgramRankShare(
                ProgramDisplayCatalog.GetName(group.Key),
                group.Count(item => item.rank == 1),
                group.Count(item => item.rank == 2),
                group.Count(item => item.rank == 3)))
            .OrderByDescending(item => item.Rank1)
            .ThenByDescending(item => item.Rank2)
            .ToList();

        var schoolTopPrograms = perSchool
            .Where(entry => entry.TopProgram is not null)
            .Select(entry => new AdminSchoolTopProgram(
                entry.SchoolId,
                entry.School,
                entry.TopProgram!,
                entry.TopProgramCount,
                entry.Students))
            .ToList();

        var selectedProgramSchools = selectedProgram is null
            ? []
            : perSchool
                .Select(entry => new AdminSchoolProgramCount(
                    entry.SchoolId,
                    entry.School,
                    entry.Students,
                    students.Where(student => (student.SchoolId ?? 0) == entry.SchoolId)
                        .Count(student => string.Equals(
                            topProgramByUser.GetValueOrDefault(student.Id),
                            selectedProgram,
                            StringComparison.OrdinalIgnoreCase))))
                .Where(entry => entry.TopProgramCount > 0)
                .OrderByDescending(entry => entry.TopProgramCount)
                .ThenBy(entry => entry.School, StringComparer.OrdinalIgnoreCase)
                .ToList();

        var latestAnswers = answersByUser.Values
            .Where(request => request is not null)
            .Cast<RecommendationRequestDto>()
            .ToList();

        var subjectAverages = Subjects
            .Select(subject => new AdminSubjectAverage(
                subject.Subject,
                latestAnswers.Count == 0
                    ? null
                    : Math.Round(latestAnswers.Average(request => subject.Score(request) * 100d / 2), 1),
                latestAnswers.Count))
            .ToList();

        var schoolAcademics = students
            .GroupBy(student => student.SchoolId)
            .Select(group =>
            {
                var schoolName = group.Key is int id && schoolById.TryGetValue(id, out var option)
                    ? option.Name
                    : "No school recorded";
                var answers = group
                    .Select(student => answersByUser.GetValueOrDefault(student.Id))
                    .Where(request => request is not null)
                    .Cast<RecommendationRequestDto>()
                    .ToList();
                return new AdminSchoolAcademic(
                    group.Key ?? 0,
                    schoolName,
                    answers.Count,
                    answers.Count == 0
                        ? null
                        : Math.Round(answers.Average(request => OverallAcademic(request)), 1),
                    Subjects.Select(subject => new AdminSubjectAverage(
                        subject.Subject,
                        answers.Count == 0 ? null : Math.Round(answers.Average(request => subject.Score(request) * 100d / 2), 1),
                        answers.Count)).ToList());
            })
            .OrderByDescending(entry => entry.AcademicRecords)
            .ThenBy(entry => entry.School, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var programAcademics = latestByUser
            .Select(pair => new
            {
                Code = topProgramByUser.GetValueOrDefault(pair.Key),
                Answers = answersByUser.GetValueOrDefault(pair.Key)
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.Code) && item.Answers is not null)
            .GroupBy(item => ProgramDisplayCatalog.Normalize(item.Code!), StringComparer.OrdinalIgnoreCase)
            .Select(group => new AdminProgramAcademic(
                ProgramDisplayCatalog.GetName(group.Key),
                group.Count(),
                Math.Round(group.Average(item => OverallAcademic(item.Answers!)), 1),
                group.Count()))
            .OrderByDescending(item => item.TopRecommendationCount)
            .ToList();

        var recentStudents = students
            .Where(student => student.CreatedAtUtc.Year > 2000)
            .OrderByDescending(student => student.CreatedAtUtc)
            .Take(6)
            .Select(student => new AdminActivityItem(
                "Registration",
                "Student registered",
                $"{student.FirstName} {student.LastName} registered",
                student.School ?? "No school recorded",
                student.CreatedAtUtc));

        var recentAssessmentRows = await AssessmentScope()
            .OrderByDescending(item => item.CompletedAtUtc)
            .ThenByDescending(item => item.Id)
            .Take(6)
            .Select(item => new { item.UserId, item.CompletedAtUtc })
            .ToListAsync(cancellationToken);

        var recentAssessments = recentAssessmentRows
            .Select(item =>
            {
                var student = students.FirstOrDefault(candidate => candidate.Id == item.UserId);
                return new AdminActivityItem(
                    "Assessment",
                    "Assessment completed",
                    $"{student?.FirstName} {student?.LastName}".Trim() + " completed an assessment",
                    student?.School ?? "No school recorded",
                    item.CompletedAtUtc);
            });

        var recentAdmin = await _db.AdminActivityLogs.AsNoTracking()
            .OrderByDescending(log => log.CreatedAtUtc)
            .Take(8)
            .Select(log => new AdminActivityItem(
                log.Category,
                log.Action,
                log.Description,
                log.ActorName,
                log.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var recentActivity = recentStudents
            .Concat(recentAssessments)
            .Concat(recentAdmin)
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(12)
            .ToList();

        var filterSummary = BuildFilterSummary(filter, schoolOptions, selectedProgram);

        return new AdminDashboardData(
            filter,
            filterSummary,
            schoolOptions,
            programOptions,
            students.Count,
            students.Count(student => assessmentsByUser.ContainsKey(student.Id)),
            students.Count(student => student.SchoolId is null),
            assessmentsByUser.Values.Sum(),
            students.Where(student => student.SchoolId.HasValue).Select(student => student.SchoolId).Distinct().Count(),
            programOptions.Count,
            recentSubmissionCount,
            perSchool,
            schoolStrandCounts,
            registrationTrend,
            strandDistribution,
            topPrograms,
            rankShares,
            schoolTopPrograms,
            selectedProgramSchools,
            subjectAverages,
            schoolAcademics,
            programAcademics,
            recentActivity,
            selectedProgram is null ? null : ProgramDisplayCatalog.GetName(selectedProgram));
    }

    public static string BuildFilterSummary(
        AdminFilterState filter,
        IReadOnlyList<AdminSchoolOption> schools,
        string? programCode)
    {
        var parts = new List<string>();
        if (filter.SchoolId is int schoolId)
        {
            parts.Add(schools.FirstOrDefault(school => school.Id == schoolId)?.Name ?? "Selected school");
        }

        if (!string.IsNullOrWhiteSpace(filter.Strand)) parts.Add($"{filter.Strand} strand");
        if (programCode is not null) parts.Add($"{ProgramDisplayCatalog.GetName(programCode)} as top recommendation");
        if (filter.From is not null || filter.To is not null)
        {
            var from = filter.From?.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) ?? "first record";
            var to = filter.To?.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) ?? "today";
            parts.Add($"{from} – {to}");
        }

        return parts.Count == 0 ? "All students and assessments" : string.Join(" · ", parts);
    }

    public static string NormalizeStrand(string? strand) =>
        string.IsNullOrWhiteSpace(strand) ||
        strand.Equals("UNSPECIFIED", StringComparison.OrdinalIgnoreCase) ||
        strand.Equals("N/A", StringComparison.OrdinalIgnoreCase)
            ? "GAS"
            : strand.Trim().ToUpperInvariant();

    public static double OverallAcademic(RecommendationRequestDto request) =>
        Subjects.Average(subject => subject.Score(request) * 100d / 2);

    public static string? TopProgramCode(AssessmentRow row)
    {
        var recommendations = DeserializeRecommendations(row.RecommendationsJson);
        return recommendations
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Program, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault()?.Program;
    }

    private static IReadOnlyList<string> RankedPrograms(AssessmentRow row) =>
        DeserializeRecommendations(row.RecommendationsJson)
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Program, StringComparer.OrdinalIgnoreCase)
            .Select(item => item.Program)
            .ToList();

    public static RecommendationRequestDto? DeserializeAnswers(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<RecommendationRequestDto>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static IReadOnlyList<ProgramScore> DeserializeRecommendations(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<ProgramScore>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public sealed record StudentRow(
        int Id,
        string FirstName,
        string LastName,
        string Email,
        int? SchoolId,
        string? School,
        DateTime CreatedAtUtc,
        bool IsActive);

    public sealed record AssessmentRow(
        int Id,
        int UserId,
        DateTime CompletedAtUtc,
        string AnswersJson,
        string RecommendationsJson);
}
