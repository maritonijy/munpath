using System.Globalization;
using System.Text;
using MunPath.Services.Documents;

namespace MunPath.Services.Admin;

public sealed record AdminReportDefinition(string Key, string Title, string Description);

public sealed record AdminReportFile(string FileName, string ContentType, byte[] Bytes);

/// <summary>
/// Builds downloadable reports from the same filtered aggregates the dashboard
/// shows. Every file carries its title, generation time, the active filter and the
/// number of records behind each figure.
/// </summary>
public sealed class AdminReportService
{
    public static readonly IReadOnlyList<AdminReportDefinition> Definitions =
    [
        new("registration", "Student registration report", "Registered students per school."),
        new("participation", "School participation report", "Schools, their students and assessment participation."),
        new("completion", "Assessment completion report", "Completed and outstanding assessments per school."),
        new("results", "Assessment results report", "Latest academic result and top model recommendation per student."),
        new("recommendation", "Program recommendation report", "Students whose top model recommendation is each program."),
        new("school-program", "School-to-program comparison", "Top recommended program per school and selected-program counts."),
        new("academic", "Academic assessment performance report", "Academic results by school and subject.")
    ];

    private readonly AdminAnalyticsService _analytics;
    private readonly AdminRecordsService _records;

    public AdminReportService(AdminAnalyticsService analytics, AdminRecordsService records)
    {
        _analytics = analytics;
        _records = records;
    }

    public static AdminReportDefinition? Find(string? key) =>
        Definitions.FirstOrDefault(definition =>
            string.Equals(definition.Key, key, StringComparison.OrdinalIgnoreCase));

    public async Task<AdminReportFile> GenerateAsync(
        string key,
        string format,
        AdminFilterState filter,
        CancellationToken cancellationToken = default)
    {
        var definition = Find(key) ?? throw new InvalidOperationException("Unknown report.");
        var data = await _analytics.LoadAsync(filter, cancellationToken);
        var generatedAt = DateTime.Now;
        var table = BuildTable(key, data, await LatestRecordsAsync(filter, cancellationToken));

        var stamp = generatedAt.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);
        var safeTitle = definition.Title.Replace(' ', '-');

        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return new AdminReportFile($"{safeTitle}-{stamp}.pdf", "application/pdf",
                BuildPdf(definition, data.FilterSummary, generatedAt, table));
        }

        return new AdminReportFile($"{safeTitle}-{stamp}.csv", "text/csv",
            BuildCsv(definition, data.FilterSummary, generatedAt, table));
    }

    private async Task<IReadOnlyList<AdminRecordRow>> LatestRecordsAsync(AdminFilterState filter, CancellationToken cancellationToken) =>
        await _records.LoadLatestPerStudentAsync(new AdminRecordFilter(
            SchoolId: filter.SchoolId,
            Strand: filter.Strand,
            ProgramCode: filter.ProgramCode,
            From: filter.From,
            To: filter.To), cancellationToken);

    private sealed record ReportTable(
        IReadOnlyList<string> Headers,
        IReadOnlyList<string[]> Rows,
        IReadOnlyList<string> Summary);

    private static ReportTable BuildTable(string key, AdminDashboardData data, IReadOnlyList<AdminRecordRow> latest)
    {
        var culture = CultureInfo.InvariantCulture;
        switch (key)
        {
            case "registration":
                return new ReportTable(
                    ["School", "Sector", "Registered students", "Share of filtered students"],
                    data.Schools.Select(school => new[]
                    {
                        school.School,
                        school.Sector,
                        school.Students.ToString(culture),
                        data.TotalStudents == 0 ? "0%" : (school.Students * 100d / data.TotalStudents).ToString("0.0", culture) + "%"
                    }).ToList(),
                    [
                        $"Total registered students in scope: {data.TotalStudents}",
                        $"Students with no recorded school: {data.StudentsWithoutSchool}",
                        $"Students who completed an assessment: {data.StudentsWithAssessment}"
                    ]);

            case "participation":
                return new ReportTable(
                    ["School", "Sector", "Students", "Assessments", "Students with an assessment", "Completion rate"],
                    data.Schools.Select(school => new[]
                    {
                        school.School, school.Sector,
                        school.Students.ToString(culture),
                        school.Assessments.ToString(culture),
                        school.CompletedStudents.ToString(culture),
                        school.CompletionRate.ToString("0.0", culture) + "%"
                    }).ToList(),
                    [
                        $"Participating schools in scope: {data.Schools.Count}",
                        $"Assessment submissions in scope: {data.TotalAssessments}",
                        "Completion rate = students with at least one saved assessment ÷ registered students."
                    ]);

            case "completion":
                return new ReportTable(
                    ["School", "Students", "Completed", "Outstanding", "Completion rate"],
                    data.Schools.Select(school => new[]
                    {
                        school.School,
                        school.Students.ToString(culture),
                        school.CompletedStudents.ToString(culture),
                        (school.Students - school.CompletedStudents).ToString(culture),
                        school.CompletionRate.ToString("0.0", culture) + "%"
                    }).ToList(),
                    [
                        $"Students with an assessment: {data.StudentsWithAssessment} of {data.TotalStudents}",
                        $"Submissions in the last 30 days: {data.RecentSubmissions}"
                    ]);

            case "results":
                return new ReportTable(
                    ["Student", "School", "Strand", "Submitted (UTC)", "Academic result %", "Top model recommendation", "Model confidence %"],
                    latest.Select(row => new[]
                    {
                        row.Student,
                        row.School ?? "No school recorded",
                        row.Strand ?? "Not recorded",
                        row.CompletedAtUtc.ToString("yyyy-MM-dd HH:mm", culture),
                        row.AcademicPercent?.ToString("0.0", culture) ?? "—",
                        row.TopProgram ?? "—",
                        row.TopConfidence.HasValue ? (row.TopConfidence.Value * 100).ToString("0.0", culture) : "—"
                    }).ToList(),
                    [
                        $"Students with a saved assessment: {latest.Count}",
                        "Academic result is computed from the stored subject answers.",
                        "Model confidence is the recommendation score only: it is not an academic grade, admission probability or the student's stated choice."
                    ]);

            case "recommendation":
                return new ReportTable(
                    ["Program (model recommendation)", "Students with this top recommendation", "Ranked 2nd", "Ranked 3rd"],
                    data.TopThreeDistribution.Select(share => new[]
                    {
                        share.Program,
                        share.Rank1.ToString(culture),
                        share.Rank2.ToString(culture),
                        share.Rank3.ToString(culture)
                    }).ToList(),
                    [
                        $"Students with recommendations in scope: {latest.Count}",
                        "Ranks come from the stored recommendation snapshot; they describe the model output, not enrolment or student preference."
                    ]);

            case "school-program":
                return new ReportTable(
                    ["School", "Students", "Top recommended program", "Students with that top recommendation"],
                    data.SchoolTopPrograms.Select(entry => new[]
                    {
                        entry.School,
                        entry.Students.ToString(culture),
                        entry.Program,
                        entry.Count.ToString(culture)
                    }).ToList(),
                    data.SelectedProgramSchools.Count > 0
                        ? [ $"Selected program: {data.SelectedProgramName}",
                            .. data.SelectedProgramSchools.Select(entry =>
                                $"{entry.School}: {entry.TopProgramCount} student(s) with this top recommendation") ]
                        : [ "No program filter applied: showing each school's most frequent top recommendation." ]);

            case "academic":
                return new ReportTable(
                    ["School", "Assessments with academic answers", "Average academic result %",
                     .. data.SubjectAverages.Select(subject => subject.Subject)],
                    data.SchoolAcademics.Select(school =>
                    {
                        var cells = new List<string>
                        {
                            school.School,
                            school.AcademicRecords.ToString(culture),
                            school.AveragePercent?.ToString("0.0", culture) ?? "—"
                        };
                        cells.AddRange(school.Subjects.Select(subject => subject.AveragePercent?.ToString("0.0", culture) ?? "—"));
                        return cells.ToArray();
                    }).ToList(),
                    [
                        $"Students with academic answers in scope: {latest.Count(row => row.AcademicPercent.HasValue)}",
                        "Averages use only students with a saved assessment; a dash means no record for that school.",
                        "Academic results are subject-answer percentages and are never derived from recommendation confidence."
                    ]);

            default:
                throw new InvalidOperationException("Unknown report.");
        }
    }

    private static byte[] BuildCsv(AdminReportDefinition definition, string filterSummary, DateTime generatedAt, ReportTable table)
    {
        var builder = new StringBuilder();
        builder.AppendLine(Csv(definition.Title));
        builder.AppendLine(Csv($"Generated (local): {generatedAt:yyyy-MM-dd HH:mm}"));
        builder.AppendLine(Csv($"Filters: {filterSummary}"));
        foreach (var line in table.Summary) builder.AppendLine(Csv(line));
        builder.AppendLine();
        builder.AppendLine(string.Join(',', table.Headers.Select(Csv)));
        foreach (var row in table.Rows) builder.AppendLine(string.Join(',', row.Select(Csv)));

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
    }

    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

    private static byte[] BuildPdf(AdminReportDefinition definition, string filterSummary, DateTime generatedAt, ReportTable table)
    {
        var doc = new PdfReportDocument();
        var left = PdfReportDocument.MarginLeft;
        var width = doc.ContentWidth;

        doc.DrawTextAt("Mun", PdfFont.Bold, 20f, left, doc.CursorY, PdfColor.Navy);
        doc.DrawTextAt("Path", PdfFont.Bold, 20f, left + doc.MeasureTextWidth("Mun", PdfFont.Bold, 20f), doc.CursorY, PdfColor.Crimson);
        doc.DrawTextAt("Administrator report", PdfFont.Regular, 9.5f, left, doc.CursorY + 24f, PdfColor.Muted);
        doc.HorizontalRule(PdfColor.Navy, 1.4f, doc.CursorY + 40f);
        doc.SetCursor(doc.CursorY + 54f);

        doc.Text(definition.Title, PdfFont.Bold, 15f, PdfColor.Navy, 6f);
        doc.Paragraph($"Generated {generatedAt:MMMM d, yyyy h:mm tt}", PdfFont.Regular, 8.5f, PdfColor.Muted, 2f);
        doc.Paragraph($"Filters: {filterSummary}", PdfFont.Regular, 8.5f, PdfColor.Muted, 8f);

        foreach (var line in table.Summary)
        {
            doc.Paragraph(line, PdfFont.Regular, 8.5f, PdfColor.Ink, 1f, 1.3f);
        }

        doc.MoveDown(6f);
        doc.HorizontalRule(PdfColor.Rule, 0.7f, doc.CursorY);
        doc.MoveDown(6f);

        var columnCount = Math.Max(1, table.Headers.Count);
        var columnWidth = width / columnCount;
        const float rowHeight = 15f;
        const float fontSize = 7.2f;

        void DrawHeader()
        {
            doc.EnsureSpace(rowHeight * 2);
            var top = doc.CursorY;
            doc.FillRect(left, top - 3f, width, rowHeight, PdfColor.Surface);
            for (var i = 0; i < table.Headers.Count; i++)
            {
                doc.DrawTextAt(Fit(table.Headers[i], columnWidth - 8f, doc, fontSize), PdfFont.Bold, fontSize,
                    left + i * columnWidth + 4f, top, PdfColor.Navy);
            }
            doc.SetCursor(top + rowHeight);
        }

        DrawHeader();
        foreach (var row in table.Rows)
        {
            if (doc.CursorY + rowHeight > PdfReportDocument.PageHeight - PdfReportDocument.MarginBottom)
            {
                doc.NewPage();
                DrawHeader();
            }

            var top = doc.CursorY;
            for (var i = 0; i < row.Length && i < table.Headers.Count; i++)
            {
                doc.DrawTextAt(Fit(row[i], columnWidth - 8f, doc, fontSize), PdfFont.Regular, fontSize,
                    left + i * columnWidth + 4f, top, PdfColor.Ink);
            }
            doc.SetCursor(top + rowHeight);
        }

        if (table.Rows.Count == 0)
        {
            doc.Paragraph("No records match the selected filters.", PdfFont.Regular, 9f, PdfColor.Muted);
        }

        doc.AddFooters("MunPath - Administrator report", "Page {0} of {1}");
        return doc.Build();
    }

    private static string Fit(string value, float maxWidth, PdfReportDocument doc, float size)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (doc.MeasureTextWidth(value, PdfFont.Regular, size) <= maxWidth) return value;
        var trimmed = value;
        while (trimmed.Length > 3 && doc.MeasureTextWidth(trimmed + "…", PdfFont.Regular, size) > maxWidth)
        {
            trimmed = trimmed[..^1];
        }
        return trimmed + "…";
    }
}
