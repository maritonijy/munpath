using System.Globalization;
using MunPath.Services.Documents;
using MunPath.Services.Recommendation;

namespace MunPath.Services.Assessment;

public sealed record AssessmentResponse(string Section, string Name, int Score, int Maximum);

public sealed record AssessmentReportData(
    string StudentName,
    string StudentEmail,
    bool EmailVerified,
    string AssessmentType,
    DateTime CompletedAtLocal,
    string? Strand,
    IReadOnlyDictionary<string, int> InterestProfile,
    IReadOnlyList<AssessmentResponse> Responses,
    IReadOnlyList<ProgramScore> Recommendations,
    DateTime PreparedAtLocal);

/// <summary>
/// Lays out a printable report from one saved assessment. Only the stored answers,
/// interest profile, and recommendation scores are used - nothing is recalculated.
/// </summary>
public static class AssessmentReportBuilder
{
    private const float Left = PdfReportDocument.MarginLeft;
    private const float Content = PdfReportDocument.PageWidth - PdfReportDocument.MarginLeft - PdfReportDocument.MarginRight;

    public static byte[] Build(AssessmentReportData data)
    {
        var doc = new PdfReportDocument();
        DrawMasthead(doc, data);
        DrawIdentityPanel(doc, data);
        DrawHighlights(doc, data);
        DrawInterestSection(doc, data);
        DrawResponsesSection(doc, data);
        DrawRecommendationsSection(doc, data);
        DrawClosingNote(doc);
        doc.AddFooters("MunPath - Career Interest Assessment report", "Page {0} of {1}");
        return doc.Build();
    }

    private static void DrawMasthead(PdfReportDocument doc, AssessmentReportData data)
    {
        var top = doc.CursorY;
        doc.DrawTextAt("MunPath", PdfFont.Bold, 19f, Left, top, PdfColor.Ink);
        doc.DrawTextAt(
            "College program guidance for Muntinlupa",
            PdfFont.Regular,
            8.4f,
            Left,
            top + 24f,
            PdfColor.Muted);
        doc.DrawTextRightAligned(
            "ASSESSMENT REPORT",
            PdfFont.Bold,
            8.2f,
            Left + Content,
            top + 7f,
            PdfColor.Crimson);
        doc.HorizontalRule(PdfColor.Ink, 1.4f, top + 40f, 0f);

        doc.SetCursor(top + 52f);
        doc.Text("Career Interest Assessment Report", PdfFont.Bold, 17f, PdfColor.Ink, spacingAfter: 5f);
        doc.Paragraph(
            $"Saved results from {data.CompletedAtLocal.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}",
            PdfFont.Regular,
            9.4f,
            PdfColor.Muted,
            spacingAfter: 16f);
    }

    private static void DrawIdentityPanel(PdfReportDocument doc, AssessmentReportData data)
    {
        const float rowHeight = 25f;
        var panelTop = doc.CursorY;
        var panelHeight = rowHeight * 3 + 14f;
        doc.FillRect(Left, panelTop, Content, panelHeight, PdfColor.Surface);

        var columnWidth = Content / 2f;
        var fields = new (string Label, string Value)[]
        {
            ("STUDENT", data.StudentName),
            ("EMAIL", $"{data.StudentEmail}{(data.EmailVerified ? " (verified)" : string.Empty)}"),
            ("SHS STRAND", DescribeStrand(data.Strand)),
            ("ASSESSMENT", data.AssessmentType),
            ("COMPLETED", data.CompletedAtLocal.ToString("MMMM d, yyyy h:mm tt", CultureInfo.InvariantCulture)),
            ("REPORT PREPARED", data.PreparedAtLocal.ToString("MMMM d, yyyy h:mm tt", CultureInfo.InvariantCulture))
        };

        for (var index = 0; index < fields.Length; index++)
        {
            var x = Left + 14f + index % 2 * columnWidth;
            var top = panelTop + 12f + index / 2 * rowHeight;
            doc.DrawTextAt(fields[index].Label, PdfFont.Bold, 7.2f, x, top, PdfColor.Crimson);
            doc.DrawTextAt(Shorten(fields[index].Value, 52), PdfFont.Regular, 9.2f, x, top + 9f, PdfColor.Ink);
        }

        doc.SetCursor(panelTop + panelHeight + 20f);
    }

    private static void DrawHighlights(PdfReportDocument doc, AssessmentReportData data)
    {
        const float boxHeight = 58f;
        const float gap = 10f;
        var boxWidth = (Content - gap * 2) / 3f;
        var top = doc.CursorY;
        var interests = data.InterestProfile.OrderByDescending(entry => entry.Value).ToArray();
        var topMatch = data.Recommendations.FirstOrDefault();

        for (var index = 0; index < 3; index++)
        {
            doc.FillRect(Left + index * (boxWidth + gap), top, boxWidth, boxHeight, PdfColor.Surface);
        }

        var firstX = Left + 12f;
        doc.DrawTextAt("TOP MATCH", PdfFont.Bold, 7.2f, firstX, top + 11f, PdfColor.Crimson);
        doc.DrawTextAt(
            topMatch is null ? "None saved" : ProgramDisplayCatalog.Normalize(topMatch.Program),
            PdfFont.Bold,
            14f,
            firstX,
            top + 23f,
            PdfColor.Ink);
        doc.DrawTextAt(
            topMatch is null ? "Complete the assessment" : $"{Math.Round(topMatch.Score * 100)}% alignment",
            PdfFont.Regular,
            8.6f,
            firstX,
            top + 43f,
            PdfColor.Muted);

        var secondX = firstX + boxWidth + gap;
        doc.DrawTextAt("INTEREST STRENGTHS", PdfFont.Bold, 7.2f, secondX, top + 11f, PdfColor.Crimson);
        doc.DrawTextAt(
            interests.Length > 0 ? interests[0].Key : "Not available",
            PdfFont.Bold,
            10.5f,
            secondX,
            top + 24f,
            PdfColor.Ink);
        doc.DrawTextAt(
            interests.Length > 1 ? $"{interests[1].Key} next" : "Complete the assessment",
            PdfFont.Regular,
            8.6f,
            secondX,
            top + 43f,
            PdfColor.Muted);

        var thirdX = secondX + boxWidth + gap;
        doc.DrawTextAt("PROGRAMS RANKED", PdfFont.Bold, 7.2f, thirdX, top + 11f, PdfColor.Crimson);
        doc.DrawTextAt(
            data.Recommendations.Count.ToString(CultureInfo.InvariantCulture),
            PdfFont.Bold,
            14f,
            thirdX,
            top + 23f,
            PdfColor.Ink);
        doc.DrawTextAt("program matches saved", PdfFont.Regular, 8.6f, thirdX, top + 43f, PdfColor.Muted);

        doc.SetCursor(top + boxHeight + 24f);
    }

    private static void DrawInterestSection(PdfReportDocument doc, AssessmentReportData data)
    {
        SectionHeading(
            doc,
            "Your interest profile",
            "Each area is shown as a percentage of the rating range used in the assessment (1 to 5).");

        var items = data.InterestProfile
            .OrderByDescending(entry => entry.Value)
            .Select(entry => new BarChartItem(entry.Key, entry.Value, $"{entry.Value}%"))
            .ToArray();

        if (items.Length == 0)
        {
            doc.Paragraph("No interest profile was saved for this assessment.", PdfFont.Regular, 9.3f, PdfColor.Muted);
            return;
        }

        doc.EnsureSpace(items.Length * 25f);
        doc.BarChart(items, PdfColor.Ink, 100f);
        doc.MoveDown(8f);
    }

    private static void DrawResponsesSection(PdfReportDocument doc, AssessmentReportData data)
    {
        SectionHeading(
            doc,
            "Your assessment responses",
            "These are the answers saved with this assessment. Subject scores count correct answers; interests and skills use a 1 to 5 rating.");

        if (data.Responses.Count == 0)
        {
            doc.Paragraph("No individual responses were saved for this assessment.", PdfFont.Regular, 9.3f, PdfColor.Muted);
            return;
        }

        foreach (var group in data.Responses.GroupBy(response => response.Section))
        {
            var rows = group.ToArray();
            doc.EnsureSpace(30f + rows.Length * 17f);
            doc.DrawTextAt(group.Key.ToUpperInvariant(), PdfFont.Bold, 8f, Left, doc.CursorY, PdfColor.Crimson);
            doc.MoveDown(13f);
            doc.DrawTextAt("RESPONSE", PdfFont.Regular, 7.5f, Left, doc.CursorY, PdfColor.Muted);
            doc.DrawTextRightAligned("SCORE", PdfFont.Regular, 7.5f, Left + Content, doc.CursorY, PdfColor.Muted);
            doc.MoveDown(11f);
            doc.HorizontalRule(PdfColor.Rule, 0.6f, doc.CursorY, 4f);

            foreach (var response in rows)
            {
                doc.EnsureSpace(17f);
                doc.DrawTextAt(response.Name, PdfFont.Regular, 9.2f, Left, doc.CursorY, PdfColor.Ink);
                doc.DrawTextRightAligned(
                    $"{response.Score} / {response.Maximum}",
                    PdfFont.Bold,
                    9.2f,
                    Left + Content,
                    doc.CursorY,
                    PdfColor.Ink);
                doc.MoveDown(17f);
            }
            doc.MoveDown(10f);
        }
    }

    private static void DrawRecommendationsSection(PdfReportDocument doc, AssessmentReportData data)
    {
        SectionHeading(
            doc,
            "Program recommendations",
            "Programs are ranked by the match score saved with this assessment. A higher score means the program aligned more closely with your answers.");

        if (data.Recommendations.Count == 0)
        {
            doc.Paragraph("No program recommendations were saved for this assessment.", PdfFont.Regular, 9.3f, PdfColor.Muted);
            return;
        }

        var chartItems = data.Recommendations
            .Select(program => new BarChartItem(
                ProgramDisplayCatalog.GetName(program.Program),
                (float)Math.Round(program.Score * 100),
                $"{Math.Round(program.Score * 100)}%"))
            .ToArray();
        doc.EnsureSpace(chartItems.Length * 25f);
        doc.BarChart(chartItems, PdfColor.Accent, 100f);
        doc.MoveDown(8f);

        foreach (var program in data.Recommendations)
        {
            var information = ProgramInformationCatalog.Get(program.Program);
            var schools = SchoolOfferingCatalog.Get(program.Program);
            var name = ProgramDisplayCatalog.GetName(program.Program);
            var percent = $"{Math.Round(program.Score * 100)}% match";

            var nameHeight = doc.MeasureParagraphHeight(name, PdfFont.Bold, 10.5f, 1.3f, Content - 90f);
            var height = nameHeight
                + doc.MeasureParagraphHeight(information.MainFocus, PdfFont.Regular, 8.8f, 1.35f, Content)
                + 46f;
            doc.EnsureSpace(height);

            var nameTop = doc.CursorY;
            doc.Paragraph(name, PdfFont.Bold, 10.5f, PdfColor.Ink, spacingAfter: 2f, width: Content - 90f);
            doc.DrawTextRightAligned(percent, PdfFont.Bold, 9.5f, Left + Content, nameTop, PdfColor.Crimson);

            doc.Paragraph(
                $"{ProgramDisplayCatalog.Normalize(program.Program)} · {information.TypicalDuration}",
                PdfFont.Regular,
                8.2f,
                PdfColor.Muted,
                spacingAfter: 3f);
            doc.Paragraph(information.MainFocus, PdfFont.Regular, 8.8f, PdfColor.Ink, spacingAfter: 3f);
            doc.Paragraph(
                schools.Count == 0
                    ? "Schools: no offering is listed in the provided data."
                    : $"Schools: {string.Join(", ", schools.Select(school => $"{school.School} ({school.Sector})"))}",
                PdfFont.Regular,
                8.4f,
                PdfColor.Muted,
                spacingAfter: 8f);
            doc.HorizontalRule(PdfColor.Rule, 0.6f, doc.CursorY, 10f);
        }
    }

    private static void DrawClosingNote(PdfReportDocument doc)
    {
        const string note =
            "These recommendations were produced from the answers saved with this assessment. " +
            "They are academic guidance, not guarantees of admission, success, or career outcomes. " +
            "MunPath currently recommends from a selected set of 11 college programs, so a preferred " +
            "program may fall outside this list. Confirm program availability and admission requirements " +
            "directly with each institution.";
        var textHeight = doc.MeasureParagraphHeight(note, PdfFont.Regular, 8.6f, 1.4f, Content - 28f);
        var panelHeight = textHeight + 30f;
        doc.EnsureSpace(panelHeight + 14f);
        var top = doc.CursorY;
        doc.FillRect(Left, top, Content, panelHeight, PdfColor.Surface);
        doc.DrawTextAt("ABOUT THIS REPORT", PdfFont.Bold, 7.2f, Left + 14f, top + 11f, PdfColor.Crimson);
        doc.SetCursor(top + 24f);
        doc.Paragraph(
            note,
            PdfFont.Regular,
            8.6f,
            PdfColor.Ink,
            spacingAfter: 0f,
            lineSpacing: 1.4f,
            width: Content - 28f,
            indent: 14f);
    }

    private static void SectionHeading(PdfReportDocument doc, string title, string description)
    {
        doc.EnsureSpace(52f);
        var top = doc.CursorY;
        doc.FillRect(Left, top + 1.5f, 3f, 12f, PdfColor.Accent);
        doc.DrawTextAt(title, PdfFont.Bold, 12.5f, Left + 11f, top, PdfColor.Ink);
        doc.MoveDown(20f);
        doc.Paragraph(description, PdfFont.Regular, 9.2f, PdfColor.Muted, spacingAfter: 10f);
    }

    private static string DescribeStrand(string? strand) => strand switch
    {
        null or "" or "UNSPECIFIED" => "Not specified",
        "ABM" => "ABM (Accountancy, Business and Management)",
        "GAS" => "GAS (General Academic Strand)",
        "HUMSS" => "HUMSS (Humanities and Social Sciences)",
        "STEM" => "STEM (Science, Technology, Engineering and Mathematics)",
        "TVL" => "TVL (Technical-Vocational-Livelihood)",
        _ => strand
    };

    private static string Shorten(string value, int maximum) =>
        value.Length <= maximum ? value : $"{value[..(maximum - 3)]}...";
}
