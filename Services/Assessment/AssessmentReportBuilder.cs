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
/// Lays out a printable report from one saved assessment.
/// Only the stored answers, interest profile, and recommendation scores are used -
/// nothing is recalculated.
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
        DrawAnalysisSection(doc, data);
        DrawInterestSection(doc, data);
        DrawResponsesSection(doc, data);
        DrawRecommendationsSection(doc, data);
        DrawClosingNote(doc);

        // Footers on all pages - use original format for compatibility
        doc.AddFooters("MunPath - Career Interest Assessment report", "Page {0} of {1}");

        return doc.Build();
    }

    /// <summary>Formal masthead with organization name, tagline, and report title.</summary>
    private static void DrawMasthead(PdfReportDocument doc, AssessmentReportData data)
    {
        var top = doc.CursorY;
        const float brandSize = 22f;

        // Keep the wordmark on one baseline with the established blue/red brand colors.
        doc.DrawTextAt("Mun", PdfFont.Bold, brandSize, Left, top, PdfColor.Navy);
        doc.DrawTextAt("Path", PdfFont.Bold, brandSize,
            Left + doc.MeasureTextWidth("Mun", PdfFont.Bold, brandSize), top, PdfColor.Crimson);
        doc.DrawTextAt("Assessment Report", PdfFont.Bold, 17f, Left, top + 29f, PdfColor.Navy);
        doc.DrawTextAt("College program guidance for Muntinlupa", PdfFont.Regular, 9.5f,
            Left, top + 52f, PdfColor.Muted);
        string completed = data.CompletedAtLocal.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
        doc.DrawTextAt("Saved results from " + completed, PdfFont.Regular, 9f,
            Left, top + 66f, PdfColor.Muted);
        doc.HorizontalRule(PdfColor.Navy, 1.8f, top + 84f, 0f);
        doc.SetCursor(top + 99f);
    }

    /// <summary>Polished identity panel with student information.</summary>
    private static void DrawIdentityPanel(PdfReportDocument doc, AssessmentReportData data)
    {
        const float gap = 12f;
        const int columnCount = 2;
        const float labelOffset = 14f;
        var columnWidth = (Content - gap) / 2f;
        const float valueWidthPadding = 28f;
        string studentName = data.StudentName;
        if (studentName.Length > 56) studentName = studentName.Substring(0, 53) + "...";
        string studentEmail = data.StudentEmail + (data.EmailVerified ? " (verified)" : "");
        string shsStrand = DescribeStrand(data.Strand);
        string assessmentType = data.AssessmentType;
        string completed = data.CompletedAtLocal.ToString("MMMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);
        string prepared = data.PreparedAtLocal.ToString("MMMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);

        var fields = new[]
        {
            ("Student", studentName, PdfColor.Crimson),
            ("Email", studentEmail, PdfColor.Muted),
            ("SHS Strand", shsStrand, PdfColor.Muted),
            ("Assessment Type", assessmentType, PdfColor.Muted),
            ("Completed", completed, PdfColor.Muted),
            ("Report Prepared", prepared, PdfColor.Muted)
        };

        // Each row is sized to its tallest wrapped value, so long values such as a
        // long SHS strand name cannot run into the next label.
        var valueWidth = columnWidth - valueWidthPadding;
        var rowHeights = new float[(fields.Length + columnCount - 1) / columnCount];
        for (var row = 0; row < rowHeights.Length; row++)
        {
            var valueHeight = 0f;
            for (var col = 0; col < columnCount; col++)
            {
                var index = row * columnCount + col;
                if (index >= fields.Length) continue;
                valueHeight = Math.Max(valueHeight,
                    doc.MeasureParagraphHeight(fields[index].Item2, PdfFont.Regular, 9.3f, 1.25f, valueWidth));
            }
            rowHeights[row] = labelOffset + valueHeight + 10f;
        }

        var panelHeight = 12f + rowHeights.Sum();
        doc.EnsureSpace(panelHeight + 12f);
        var panelTop = doc.CursorY;

        // Panel background and top rule
        doc.FillRect(Left, panelTop, Content, panelHeight, PdfColor.Surface);
        doc.HorizontalRule(PdfColor.Rule, 0.5f, panelTop, 0f);

        var rowTop = panelTop + 12f;
        for (var row = 0; row < rowHeights.Length; row++)
        {
            for (var col = 0; col < columnCount; col++)
            {
                var index = row * columnCount + col;
                if (index >= fields.Length) continue;
                var x = Left + col * (columnWidth + gap) + 14f;

                // Label: bold crimson
                doc.DrawTextAt(fields[index].Item1, PdfFont.Bold, 8.5f, x, rowTop, fields[index].Item3);

                // Value: regular ink black
                doc.DrawParagraphAt(fields[index].Item2, PdfFont.Regular, 9.3f,
                    x, rowTop + labelOffset, valueWidth, PdfColor.Ink, lineSpacing: 1.25f);
            }
            rowTop += rowHeights[row];
        }

        // Bottom rule
        doc.HorizontalRule(PdfColor.Rule, 0.5f, panelTop + panelHeight - 4f, 4f);
        doc.SetCursor(panelTop + panelHeight + 16f);
    }

    /// <summary>Highlights panel with top match, interests, and program count.</summary>
    private static void DrawHighlights(PdfReportDocument doc, AssessmentReportData data)
    {
        const float boxHeight = 56f;
        const float gap = 10f;
        var boxWidth = (Content - gap * 2) / 3f;
        var top = doc.CursorY;

        // Three side-by-side boxes with surface background
        for (var index = 0; index < 3; index++)
        {
            doc.FillRect(Left + index * (boxWidth + gap), top, boxWidth, boxHeight, PdfColor.Surface);
        }

        // Box 1: TOP MATCH (left) - crimson heading
        var firstX = Left + 10f;
        doc.DrawTextAt("TOP MATCH", PdfFont.Bold, 7f, firstX, top + 10f, PdfColor.Crimson);
        var topMatch = data.Recommendations.FirstOrDefault();
        string topMatchStr = topMatch is null ? "None saved" : ProgramDisplayCatalog.Normalize(topMatch.Program);
        doc.DrawTextAt(topMatchStr, PdfFont.Bold, 14f, firstX, top + 24f, PdfColor.Ink);
        string alignmentStr = topMatch is null
            ? "Complete the assessment"
            : Math.Round(topMatch.Score * 100) + "% alignment";
        doc.DrawTextAt(alignmentStr, PdfFont.Regular, 8.5f, firstX, top + 44f, PdfColor.Muted);

        // Box 2: INTEREST STRENGTHS (middle) - crimson heading
        var secondX = firstX + boxWidth + gap;
        doc.DrawTextAt("INTEREST STRENGTHS", PdfFont.Bold, 7f, secondX, top + 10f, PdfColor.Crimson);
        var interests = data.InterestProfile.OrderByDescending(entry => entry.Value).ToArray();
        string firstInterest = interests.Length > 0 ? interests[0].Key : "Not available";
        doc.DrawTextAt(firstInterest, PdfFont.Bold, 10f, secondX, top + 24f, PdfColor.Ink);
        string secondInterest = interests.Length > 1
            ? interests[1].Key + " next"
            : "Complete the assessment";
        doc.DrawTextAt(secondInterest, PdfFont.Regular, 8.5f, secondX, top + 44f, PdfColor.Muted);

        // Box 3: PROGRAMS RANKED (right) - crimson heading
        var thirdX = secondX + boxWidth + gap;
        doc.DrawTextAt("PROGRAMS RANKED", PdfFont.Bold, 7f, thirdX, top + 10f, PdfColor.Crimson);
        doc.DrawTextAt(data.Recommendations.Count.ToString(CultureInfo.InvariantCulture),
            PdfFont.Bold, 14f, thirdX, top + 24f, PdfColor.Ink);
        doc.DrawTextAt("program matches saved", PdfFont.Regular, 8.5f, thirdX, top + 44f, PdfColor.Muted);

        doc.MoveDown(boxHeight + 28f);
    }

    /// <summary>Short narrative reading of the saved interest profile and top match.</summary>
    private static void DrawAnalysisSection(PdfReportDocument doc, AssessmentReportData data)
    {
        var interests = data.InterestProfile.OrderByDescending(entry => entry.Value).ToArray();
        var topProgram = data.Recommendations.FirstOrDefault();
        if (interests.Length == 0 && topProgram is null) return;

        SectionHeading(doc, "Analysis",
            "A short reading of the scores saved with this assessment. It summarizes the saved results and does not recalculate them.");

        if (interests.Length > 0)
        {
            var strongest = interests[0];
            string secondArea = interests.Length > 1
                ? $" The next strongest area is {interests[1].Key} ({interests[1].Value}%)."
                : string.Empty;
            doc.Paragraph(
                $"Your strongest interest area is {strongest.Key} ({strongest.Value}%)." + secondArea +
                " Interest scores show how you rated each area on the assessment's 1 to 5 scale, expressed as a percentage.",
                PdfFont.Regular, 9.2f, PdfColor.Ink, spacingAfter: 7f, lineSpacing: 1.4f);

            if (interests.Length > 2)
            {
                var lowest = interests[^1];
                doc.Paragraph(
                    $"The lowest-rated area is {lowest.Key} ({lowest.Value}%). A lower score is not a limitation; it only means those activities appealed to you less than the others.",
                    PdfFont.Regular, 9.2f, PdfColor.Ink, spacingAfter: 7f, lineSpacing: 1.4f);
            }
        }

        if (topProgram is not null)
        {
            var information = ProgramInformationCatalog.Get(topProgram.Program);
            var topName = ProgramDisplayCatalog.GetName(topProgram.Program);
            var topPercent = Math.Round(topProgram.Score * 100);
            doc.Paragraph(
                $"The closest program match is {topName} at {topPercent}% alignment. {information.MainFocus}",
                PdfFont.Regular, 9.2f, PdfColor.Ink, spacingAfter: 7f, lineSpacing: 1.4f);

            var schools = SchoolOfferingCatalog.Get(topProgram.Program);
            if (schools.Count > 0)
            {
                var schoolList = string.Join(", ", schools.Select(school => school.School));
                doc.Paragraph(
                    $"That program is listed by {schools.Count} institution{(schools.Count == 1 ? "" : "s")} in the catalog: {schoolList}. Addresses appear with each program recommendation below.",
                    PdfFont.Regular, 9.2f, PdfColor.Muted, spacingAfter: 4f, lineSpacing: 1.4f);
            }
        }

        doc.MoveDown(6f);
    }

    /// <summary>Interest profile section with formal heading.</summary>
    private static void DrawInterestSection(PdfReportDocument doc, AssessmentReportData data)
    {
        // Section heading with gold accent bar and navy title
        doc.EnsureSpace(56f);
        var sectionTop = doc.CursorY;
        doc.FillRect(Left, sectionTop + 2f, 4f, 14f, PdfColor.Gold);
        doc.DrawTextAt("Your interest profile", PdfFont.Bold, 13f, Left + 12f, sectionTop, PdfColor.Navy);
        doc.MoveDown(22f);
        doc.Paragraph("Each area is shown as a percentage of the rating range used in the assessment (1 to 5).",
            PdfFont.Regular, 9.2f, PdfColor.Muted, spacingAfter: 12f);

        var items = data.InterestProfile
            .OrderByDescending(entry => entry.Value)
            .Select(entry => new BarChartItem(entry.Key, entry.Value, entry.Value + "%"))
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

    /// <summary>Assessment responses section with formal heading.</summary>
    private static void DrawResponsesSection(PdfReportDocument doc, AssessmentReportData data)
    {
        // Section heading with gold accent bar and navy title
        doc.EnsureSpace(56f);
        var sectionTop = doc.CursorY;
        doc.FillRect(Left, sectionTop + 2f, 4f, 14f, PdfColor.Gold);
        doc.DrawTextAt("Your assessment responses", PdfFont.Bold, 13f, Left + 12f, sectionTop, PdfColor.Navy);
        doc.MoveDown(22f);
        doc.Paragraph("These are the answers saved with this assessment. Subject scores count correct answers; interests and skills use a 1 to 5 rating.",
            PdfFont.Regular, 9.2f, PdfColor.Muted, spacingAfter: 12f);

        if (data.Responses.Count == 0)
        {
            doc.Paragraph("No individual responses were saved for this assessment.", PdfFont.Regular, 9.3f, PdfColor.Muted);
            return;
        }

        foreach (var group in data.Responses.GroupBy(response => response.Section))
        {
            var rows = group.ToArray();
            doc.EnsureSpace(30f + rows.Length * 17f);

            // Section header in crimson
            doc.DrawTextAt(group.Key.ToUpperInvariant(), PdfFont.Bold, 8f, Left, doc.CursorY, PdfColor.Crimson);
            doc.MoveDown(14f);

            // Column headers
            doc.DrawTextAt("RESPONSE", PdfFont.Regular, 7.5f, Left, doc.CursorY, PdfColor.Muted);
            doc.DrawTextRightAligned("SCORE", PdfFont.Regular, 7.5f, Left + Content, doc.CursorY, PdfColor.Muted);
            doc.MoveDown(11f);

            // Rule under headers
            doc.HorizontalRule(PdfColor.Rule, 0.5f, doc.CursorY, 4f);
            doc.MoveDown(9f);

            foreach (var response in rows)
            {
                doc.EnsureSpace(17f);
                doc.DrawTextAt(response.Name, PdfFont.Regular, 9.2f, Left, doc.CursorY, PdfColor.Ink);
                doc.DrawTextRightAligned(
                    response.Score + " / " + response.Maximum,
                    PdfFont.Bold, 9.2f,
                    Left + Content,
                    doc.CursorY,
                    PdfColor.Ink);
                doc.MoveDown(17f);
            }
            doc.MoveDown(12f);
        }
    }

    /// <summary>Program recommendations section with ranked bar chart.</summary>
    private static void DrawRecommendationsSection(PdfReportDocument doc, AssessmentReportData data)
    {
        // Section heading with gold accent bar and navy title
        doc.EnsureSpace(56f);
        var sectionTop = doc.CursorY;
        doc.FillRect(Left, sectionTop + 2f, 4f, 14f, PdfColor.Gold);
        doc.DrawTextAt("Program recommendations", PdfFont.Bold, 13f, Left + 12f, sectionTop, PdfColor.Navy);
        doc.MoveDown(22f);
        doc.Paragraph("Programs are ranked by the match score saved with this assessment. A higher score means the program aligned more closely with your answers.",
            PdfFont.Regular, 9.2f, PdfColor.Muted, spacingAfter: 12f);

        if (data.Recommendations.Count == 0)
        {
            doc.Paragraph("No program recommendations were saved for this assessment.", PdfFont.Regular, 9.3f, PdfColor.Muted);
            return;
        }

        var chartItems = data.Recommendations
            .Select(program => new BarChartItem(
                ProgramDisplayCatalog.GetName(program.Program),
                (float)Math.Round(program.Score * 100),
                Math.Round(program.Score * 100) + "% match"))
            .ToArray();
        doc.EnsureSpace(chartItems.Length * 25f);
        doc.BarChart(chartItems, PdfColor.Accent, 100f);
        doc.MoveDown(8f);

        foreach (var program in data.Recommendations)
        {
            var information = ProgramInformationCatalog.Get(program.Program);
            var schools = SchoolOfferingCatalog.Get(program.Program);
            var name = ProgramDisplayCatalog.GetName(program.Program);
            var percent = Math.Round(program.Score * 100) + "% match";

            var nameHeight = doc.MeasureParagraphHeight(name, PdfFont.Bold, 10.5f, 1.3f, Content - 100f);
            var focusHeight = doc.MeasureParagraphHeight(information.MainFocus, PdfFont.Regular, 8.8f, 1.35f, Content);
            // Keep the program heading, its focus, and the school heading together.
            doc.EnsureSpace(nameHeight + focusHeight + 54f);

            var nameTop = doc.CursorY;

            // Program name in bold ink
            doc.Paragraph(name, PdfFont.Bold, 10.5f, PdfColor.Ink, spacingAfter: 2f, width: Content - 100f);

            // Percent match right-aligned in crimson
            doc.DrawTextRightAligned(percent, PdfFont.Bold, 9.5f, Left + Content, nameTop, PdfColor.Crimson);

            // Main focus
            doc.Paragraph(information.MainFocus, PdfFont.Regular, 8.8f, PdfColor.Ink, spacingAfter: 5f);

            // Schools offering the program, each with the address published by the school.
            doc.DrawTextAt(
                schools.Count == 0 ? "SCHOOLS OFFERING THIS PROGRAM" : $"SCHOOLS OFFERING THIS PROGRAM ({schools.Count})",
                PdfFont.Bold, 7.5f, Left, doc.CursorY, PdfColor.Crimson);
            doc.MoveDown(13f);

            if (schools.Count == 0)
            {
                doc.Paragraph("No institution is listed for this program in the provided data.",
                    PdfFont.Regular, 8.4f, PdfColor.Muted, spacingAfter: 6f);
            }
            else
            {
                const float schoolIndent = 10f;
                const float detailIndent = 24f;
                foreach (var school in schools)
                {
                    var detail = school.Detail;
                    var address = SchoolProfileCatalog.Get(school.School)?.Address;
                    var heading = "- " + school.School + " (" + school.Sector + ")";

                    var headingHeight = doc.MeasureParagraphHeight(heading, PdfFont.Bold, 8.8f, 1.3f, Content - schoolIndent - 10f);
                    var detailHeight = string.IsNullOrWhiteSpace(detail)
                        ? 0f
                        : doc.MeasureParagraphHeight(detail, PdfFont.Regular, 8.2f, 1.3f, Content - detailIndent - 14f);
                    var addressHeight = string.IsNullOrWhiteSpace(address)
                        ? 0f
                        : doc.MeasureParagraphHeight(address, PdfFont.Regular, 8.2f, 1.3f, Content - detailIndent - 14f);
                    doc.EnsureSpace(headingHeight + detailHeight + addressHeight + 12f);

                    doc.Paragraph(heading, PdfFont.Bold, 8.8f, PdfColor.Ink,
                        spacingAfter: 1f, lineSpacing: 1.3f, width: Content - 10f, indent: schoolIndent);
                    if (!string.IsNullOrWhiteSpace(detail))
                    {
                        doc.Paragraph(detail, PdfFont.Regular, 8.2f, PdfColor.Muted,
                            spacingAfter: 1f, lineSpacing: 1.3f, width: Content - 14f, indent: detailIndent);
                    }
                    if (!string.IsNullOrWhiteSpace(address))
                    {
                        doc.Paragraph(address, PdfFont.Regular, 8.2f, PdfColor.Muted,
                            spacingAfter: 0f, lineSpacing: 1.3f, width: Content - 14f, indent: detailIndent);
                    }
                    doc.MoveDown(10f);
                }
            }

            // Separator rule between recommendations, then clear space before the next block.
            doc.HorizontalRule(PdfColor.Rule, 0.6f, doc.CursorY, 0f);
            doc.MoveDown(16f);
        }
    }

    /// <summary>Closing note panel with formal about section.</summary>
    private static void DrawClosingNote(PdfReportDocument doc)
    {
        string note =
            "These recommendations were produced from the answers saved with this assessment. " +
            "They are academic guidance, not guarantees of admission, success, or career outcomes. " +
            "MunPath currently recommends from a selected set of college programs, so a preferred " +
            "program may fall outside this list. Confirm program availability and admission requirements " +
            "directly with each institution.";

        var textHeight = doc.MeasureParagraphHeight(note, PdfFont.Regular, 8.6f, 1.4f, Content - 28f);
        var panelHeight = textHeight + 38f;
        doc.EnsureSpace(panelHeight + 16f);

        var top = doc.CursorY;

        // Panel background
        doc.FillRect(Left, top, Content, panelHeight, PdfColor.Surface);

        // Header label in crimson
        doc.DrawTextAt("ABOUT THIS REPORT", PdfFont.Bold, 7.5f, Left + 14f, top + 12f, PdfColor.Crimson);
        doc.SetCursor(top + 28f);

        // Note text with improved formatting
        doc.Paragraph(note, PdfFont.Regular, 8.6f, PdfColor.Ink,
            spacingAfter: 2f, lineSpacing: 1.45f, width: Content - 28f, indent: 14f);
    }

    /// <summary>Formal section heading with gold accent bar and navy title.</summary>
    private static void SectionHeading(PdfReportDocument doc, string title, string description)
    {
        doc.EnsureSpace(56f);
        var top = doc.CursorY;

        // Gold accent bar at left
        doc.FillRect(Left, top + 2f, 4f, 14f, PdfColor.Gold);

        // Section title in navy
        doc.DrawTextAt(title, PdfFont.Bold, 13f, Left + 12f, top, PdfColor.Navy);
        doc.MoveDown(22f);

        // Description in muted
        doc.Paragraph(description, PdfFont.Regular, 9.2f, PdfColor.Muted, spacingAfter: 12f);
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
}
