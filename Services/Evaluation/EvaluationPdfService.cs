using System.Diagnostics;
using System.IO.Compression;
using System.Xml.Linq;
using MunPath.Models.Evaluation;

namespace MunPath.Services.Evaluation;

public sealed class EvaluationPdfService
{
    private static readonly XNamespace Word = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private readonly string _contentRoot;
    private readonly string _libreOfficePath;

    public EvaluationPdfService(IWebHostEnvironment environment, IConfiguration configuration)
    {
        _contentRoot = environment.ContentRootPath;
        _libreOfficePath = configuration["EvaluationPdf:LibreOfficePath"] ?? "libreoffice";
    }

    public async Task<byte[]> GenerateAsync(EvaluationFormViewModel form, EvaluationInstrument instrument, CancellationToken cancellationToken = default)
    {
        var templatePath = GetTemplatePath(instrument);
        var filledTemplate = FillTemplate(await File.ReadAllBytesAsync(templatePath, cancellationToken), form, instrument);
        return await ConvertToPdfAsync(filledTemplate, cancellationToken);
    }

    public async Task<byte[]> GenerateConsolidatedAsync(IReadOnlyList<EvaluationDetailsPageViewModel> submissions, CancellationToken cancellationToken = default)
    {
        if (submissions.Count == 0) throw new InvalidOperationException("There are no submissions to include in the PDF.");
        var instrument = submissions[0].Instrument;
        if (submissions.Any(item => item.Instrument.Type != instrument.Type))
            throw new ArgumentException("A consolidated PDF can only contain one respondent type.", nameof(submissions));

        var template = await File.ReadAllBytesAsync(GetTemplatePath(instrument), cancellationToken);
        var documents = submissions.Select(item => FillTemplate(template, item.Form, instrument)).ToArray();
        return await ConvertToPdfAsync(MergeDocuments(documents), cancellationToken);
    }

    private string GetTemplatePath(EvaluationInstrument instrument)
    {
        var templateFile = instrument.Type == "it-professional" ? "ItProfessional.docx" : "ActualUser.docx";
        var templatePath = Path.Combine(_contentRoot, "Templates", "Evaluation", templateFile);
        if (!File.Exists(templatePath)) templatePath = Path.Combine(AppContext.BaseDirectory, "Templates", "Evaluation", templateFile);
        if (!File.Exists(templatePath)) throw new FileNotFoundException("The evaluation document template is missing from the application.", templatePath);
        return templatePath;
    }

    private async Task<byte[]> ConvertToPdfAsync(byte[] document, CancellationToken cancellationToken)
    {
        var workingDirectory = Path.Combine(Path.GetTempPath(), $"munpath-evaluation-{Guid.NewGuid():N}");
        var profileDirectory = Path.Combine(workingDirectory, "lo-profile");
        var configDirectory = Path.Combine(workingDirectory, "config");
        var cacheDirectory = Path.Combine(workingDirectory, "cache");
        var runtimeDirectory = Path.Combine(workingDirectory, "runtime");
        Directory.CreateDirectory(workingDirectory);
        Directory.CreateDirectory(profileDirectory);
        Directory.CreateDirectory(configDirectory);
        Directory.CreateDirectory(cacheDirectory);
        Directory.CreateDirectory(runtimeDirectory);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(runtimeDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        try
        {
            var docxPath = Path.Combine(workingDirectory, "evaluation.docx");
            var pdfPath = Path.Combine(workingDirectory, "evaluation.pdf");
            await File.WriteAllBytesAsync(docxPath, document, cancellationToken);

            var startInfo = new ProcessStartInfo
            {
                FileName = _libreOfficePath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.ArgumentList.Add("--headless");
            startInfo.ArgumentList.Add("--invisible");
            startInfo.ArgumentList.Add("--norestore");
            startInfo.ArgumentList.Add("--nodefault");
            startInfo.ArgumentList.Add("--nolockcheck");
            startInfo.ArgumentList.Add($"-env:UserInstallation={new Uri(profileDirectory + Path.DirectorySeparatorChar).AbsoluteUri}");
            startInfo.ArgumentList.Add("--convert-to");
            startInfo.ArgumentList.Add("pdf");
            startInfo.ArgumentList.Add("--outdir");
            startInfo.ArgumentList.Add(workingDirectory);
            startInfo.ArgumentList.Add(docxPath);
            startInfo.Environment["XDG_CONFIG_HOME"] = configDirectory;
            startInfo.Environment["XDG_CACHE_HOME"] = cacheDirectory;
            startInfo.Environment["XDG_RUNTIME_DIR"] = runtimeDirectory;
            startInfo.Environment["GSETTINGS_BACKEND"] = "memory";

            using var process = new Process { StartInfo = startInfo };
            if (!process.Start())
            {
                throw new InvalidOperationException("LibreOffice could not be started to convert the evaluation to PDF.");
            }

            var standardOutput = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var standardError = process.StandardError.ReadToEndAsync(cancellationToken);
            try
            {
                await process.WaitForExitAsync(cancellationToken).WaitAsync(TimeSpan.FromSeconds(60), cancellationToken);
            }
            catch (TimeoutException)
            {
                process.Kill(entireProcessTree: true);
                throw new InvalidOperationException("LibreOffice took too long to generate the evaluation PDF.");
            }
            var output = await standardOutput;
            var error = await standardError;
            if (process.ExitCode != 0 || !File.Exists(pdfPath))
            {
                throw new InvalidOperationException($"LibreOffice PDF conversion failed. {error} {output} Ensure LibreOffice Writer is installed or configure EvaluationPdf:LibreOfficePath.".Trim());
            }

            return await File.ReadAllBytesAsync(pdfPath, cancellationToken);
        }
        finally
        {
            try
            {
                Directory.Delete(workingDirectory, recursive: true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static byte[] MergeDocuments(IReadOnlyList<byte[]> documents)
    {
        using var output = new MemoryStream();
        output.Write(documents[0]);
        output.Position = 0;
        using (var destination = new ZipArchive(output, ZipArchiveMode.Update, leaveOpen: true))
        {
            var documentEntry = destination.GetEntry("word/document.xml")!;
            XDocument merged;
            using (var stream = documentEntry.Open()) merged = XDocument.Load(stream);
            var mergedBody = merged.Root!.Element(Word + "body")!;
            var sectionProperties = mergedBody.Element(Word + "sectPr");
            for (var index = 1; index < documents.Count; index++)
            {
                using var sourceStream = new MemoryStream(documents[index]);
                using var sourceArchive = new ZipArchive(sourceStream, ZipArchiveMode.Read);
                using var sourceXml = sourceArchive.GetEntry("word/document.xml")!.Open();
                var source = XDocument.Load(sourceXml);
                var sourceBody = source.Root!.Element(Word + "body")!;
                mergedBody.Add(new XElement(Word + "p", new XElement(Word + "r", new XElement(Word + "br", new XAttribute(Word + "type", "page")))));
                foreach (var element in sourceBody.Elements().Where(element => element.Name != Word + "sectPr"))
                    mergedBody.Add(new XElement(element));
            }
            if (sectionProperties is not null) sectionProperties.Remove();
            mergedBody.Add(sectionProperties);
            documentEntry.Delete();
            using var replacement = destination.CreateEntry("word/document.xml", CompressionLevel.Optimal).Open();
            merged.Save(replacement, SaveOptions.DisableFormatting);
        }
        return output.ToArray();
    }

    private static byte[] FillTemplate(byte[] template, EvaluationFormViewModel form, EvaluationInstrument instrument)
    {
        using var documentBytes = new MemoryStream();
        documentBytes.Write(template);
        documentBytes.Position = 0;

        using (var archive = new ZipArchive(documentBytes, ZipArchiveMode.Update, leaveOpen: true))
        {
            var entry = archive.GetEntry("word/document.xml")
                ?? throw new InvalidDataException("The evaluation template has no Word document content.");
            XDocument xml;
            using (var stream = entry.Open()) xml = XDocument.Load(stream);
            var body = xml.Root?.Element(Word + "body")
                ?? throw new InvalidDataException("The evaluation template has no Word document body.");
            var tables = body.Elements(Word + "tbl").ToArray();
            if (tables.Length < 4) throw new InvalidDataException("The evaluation template is missing its expected tables.");

            ReplaceBodyParagraph(body, text => text.Contains("TITLE OF THE CAPSTONE PROJECT", StringComparison.Ordinal), "MunPath");
            var detailRows = tables[0].Elements(Word + "tr").ToArray();
            if (detailRows.Length < 2) throw new InvalidDataException("The respondent details table is incomplete.");
            var dateCell = detailRows[0].Elements(Word + "tc").ElementAtOrDefault(1);
            var nameCell = detailRows[1].Elements(Word + "tc").ElementAtOrDefault(0);
            var positionCell = detailRows[1].Elements(Word + "tc").ElementAtOrDefault(1);
            if (dateCell is null || nameCell is null || positionCell is null)
                throw new InvalidDataException("The respondent details fields are missing from the template.");
            FillLabeledField(dateCell, $"{form.EvaluationDate!.Value:MMMM d, yyyy}");
            FillLabeledField(nameCell, form.Name);
            FillLabeledField(positionCell, form.Position);

            var indicatorRows = tables[2].Elements(Word + "tr").ToArray();
            var questionRows = indicatorRows
                .Where(row => row.Elements(Word + "tc").Count() == 7)
                .Where(row => !GetParagraphText(row).StartsWith("INDICATORS", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (questionRows.Length != instrument.QuestionCount || form.Ratings.Count != instrument.QuestionCount)
                throw new InvalidDataException("The saved evaluation does not match the instrument template.");

            for (var index = 0; index < questionRows.Length; index++)
            {
                var cells = questionRows[index].Elements(Word + "tc").ToArray();
                var selectedCell = form.Ratings[index] switch
                {
                    5 => 1,
                    4 => 2,
                    3 => 3,
                    2 => 4,
                    1 => 5,
                    6 => 6,
                    _ => -1
                };
                for (var cellIndex = 1; cellIndex < cells.Length; cellIndex++)
                    SetCellText(cells[cellIndex], cellIndex == selectedCell ? "☒" : "☐");
            }

            var summaryRows = tables[3].Elements(Word + "tr").ToArray();
            if (summaryRows.Length < instrument.Sections.Count + 2)
                throw new InvalidDataException("The evaluation summary table is incomplete.");

            var allRatings = new List<int>();
            for (var index = 0; index < instrument.Sections.Count; index++)
            {
                var section = instrument.Sections[index];
                var ratings = section.Questions
                    .Select(question => form.Ratings[question.Index])
                    .Where(rating => rating is >= 1 and <= 5)
                    .Select(rating => rating!.Value)
                    .ToArray();
                allRatings.AddRange(ratings);
                var cells = summaryRows[index + 1].Elements(Word + "tc").ToArray();
                if (cells.Length < 3) continue;
                var mean = ratings.Length == 0 ? "N/A" : ratings.Average().ToString("0.00");
                var remarks = ratings.Length == 0 ? "N/A" : Interpret(ratings.Average());
                SetCellText(cells[1], mean);
                SetCellText(cells[2], remarks);
            }

            var overall = summaryRows[^1].Elements(Word + "tc").ToArray();
            if (overall.Length >= 3)
            {
                var overallMean = allRatings.Count == 0 ? (double?)null : allRatings.Average();
                SetCellText(overall[1], overallMean?.ToString("0.00") ?? "N/A");
                SetCellText(overall[2], overallMean is null ? "N/A" : Interpret(overallMean.Value));
            }

            if (instrument.Type == "it-professional")
            {
                FillCommentParagraphs(body, "TECHNICAL COMMENTS AND RECOMMENDATIONS:", form.Comments, 3);
                FillRecommendationParagraph(body, form.OverallRecommendation);
            }
            else
            {
                FillCommentParagraphs(body, "Comments and Suggestions:", form.Comments, 2);
                ReplaceBodyParagraph(body, text => text.StartsWith("Action Taken (for researchers):", StringComparison.Ordinal),
                    $"Action Taken (for researchers): {form.ActionTaken ?? "Not provided"}");
            }

            entry.Delete();
            var replacement = archive.CreateEntry("word/document.xml", CompressionLevel.Optimal);
            using var replacementStream = replacement.Open();
            xml.Save(replacementStream, SaveOptions.DisableFormatting);
        }

        return documentBytes.ToArray();
    }

    private static void FillCommentParagraphs(XElement body, string label, string? comments, int lineCount)
    {
        ReplaceBodyParagraph(body, text => text == label, label);
        var placeholders = body.Elements(Word + "p")
            .Where(paragraph => GetParagraphText(paragraph).Trim().Trim('_').Length == 0 && GetParagraphText(paragraph).Contains('_'))
            .ToArray();
        var lines = (comments ?? "").Replace("\r", "").Split('\n', StringSplitOptions.None);
        for (var index = 0; index < Math.Min(lineCount, placeholders.Length); index++)
            SetParagraphText(placeholders[index], lines.ElementAtOrDefault(index) ?? "");
    }

    private static void FillRecommendationParagraph(XElement body, string? selected)
    {
        var options = new[] { "Acceptable", "Acceptable with revisions", "Requires major improvement" };
        var paragraph = body.Elements(Word + "p").FirstOrDefault(item =>
            GetParagraphText(item).StartsWith("OVERALL ASSESSMENT / RECOMMENDATION:", StringComparison.Ordinal));
        if (paragraph is null) return;

        var checkboxRuns = paragraph.Elements(Word + "r")
            .Where(run => string.Concat(run.Descendants(Word + "t").Select(text => text.Value)) == "☐")
            .ToArray();
        for (var index = 0; index < Math.Min(options.Length, checkboxRuns.Length); index++)
            SetRunText(checkboxRuns[index], options[index] == selected ? "☒" : "☐");
    }

    private static void ReplaceBodyParagraph(XElement body, Func<string, bool> predicate, string replacement)
    {
        var paragraph = body.Elements(Word + "p").FirstOrDefault(item => predicate(GetParagraphText(item)));
        if (paragraph is not null) SetParagraphText(paragraph, replacement);
    }

    private static string GetParagraphText(XElement paragraph) =>
        string.Concat(paragraph.Descendants(Word + "t").Select(text => text.Value));

    private static void SetCellText(XElement cell, string value)
    {
        var paragraph = cell.Elements(Word + "p").FirstOrDefault();
        if (paragraph is null)
        {
            paragraph = new XElement(Word + "p");
            cell.Add(paragraph);
        }
        SetParagraphText(paragraph, value);
    }

    private static void FillLabeledField(XElement cell, string value)
    {
        var placeholder = cell.Descendants(Word + "t").FirstOrDefault(text => text.Value.Contains('_'))
            ?? throw new InvalidDataException("A labeled respondent field is missing its blank line in the template.");
        var underscoreIndex = placeholder.Value.IndexOf('_');
        placeholder.Value = placeholder.Value[..underscoreIndex] + value;
    }

    private static void SetParagraphText(XElement paragraph, string value)
    {
        var runs = paragraph.Elements(Word + "r").ToArray();
        var run = runs.FirstOrDefault() ?? new XElement(Word + "r");
        var runProperties = run.Element(Word + "rPr") is { } properties ? new XElement(properties) : null;
        run.RemoveNodes();
        if (runProperties is not null) run.Add(runProperties);
        foreach (var extraRun in runs.Skip(1)) extraRun.Remove();
        var text = new XElement(Word + "t", value);
        if (value.Length > 0 && (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1])))
            text.SetAttributeValue(XNamespace.Xml + "space", "preserve");
        run.Add(text);
        if (runs.Length == 0) paragraph.Add(run);
    }

    private static void SetRunText(XElement run, string value)
    {
        foreach (var text in run.Elements(Word + "t").ToArray()) text.Remove();
        run.Add(new XElement(Word + "t", value));
    }

    public static string RatingName(int rating) => rating switch
    {
        5 => "Excellent",
        4 => "Very Good",
        3 => "Good",
        2 => "Fair",
        1 => "Poor",
        _ => "Not Applicable"
    };

    private static string Interpret(double mean) => mean switch
    {
        >= 4.21 => "Excellent",
        >= 3.41 => "Very Good",
        >= 2.61 => "Good",
        >= 1.81 => "Fair",
        _ => "Poor"
    };
}
