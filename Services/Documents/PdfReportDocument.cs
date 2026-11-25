using System.Globalization;
using System.Text;

namespace MunPath.Services.Documents;

public enum PdfFont
{
    Regular,
    Bold,
    Italic
}

public readonly record struct PdfColor(byte R, byte G, byte B)
{
    public static readonly PdfColor Ink = new(20, 41, 90);
    public static readonly PdfColor Muted = new(94, 103, 124);
    public static readonly PdfColor Accent = new(229, 161, 23);
    public static readonly PdfColor Crimson = new(194, 18, 43);
    public static readonly PdfColor Surface = new(244, 246, 251);
    public static readonly PdfColor Track = new(226, 231, 240);
    public static readonly PdfColor Rule = new(206, 212, 226);
    public static readonly PdfColor Gold = new(229, 161, 23);
    public static readonly PdfColor Navy = new(20, 41, 90);
    public static readonly PdfColor DarkNavy = new(15, 30, 60);
    public static readonly PdfColor LightGold = new(255, 215, 0);
    public static readonly PdfColor PaleGold = new(255, 236, 179);

    public string FillOperator
    {
        get { return Channel(R) + " " + Channel(G) + " " + Channel(B) + " rg"; }
    }

    public string StrokeOperator
    {
        get { return Channel(R) + " " + Channel(G) + " " + Channel(B) + " RG"; }
    }

    private static string Channel(byte value) => (value / 255f).ToString("0.###", CultureInfo.InvariantCulture);
}

/// <summary>
/// Formal, dependency-free PDF writer for printable reports.
/// Supports wrapped text with standard Helvetica faces, filled rectangles,
/// rules, and pagination. Vector-drawn charts stay sharp at any size.
/// </summary>
public sealed class PdfReportDocument
{
    public const float PageWidth = 595.28f;
    public const float PageHeight = 841.89f;
    public const float MarginLeft = 52f;
    public const float MarginRight = 52f;
    public const float MarginTop = 50f;
    public const float MarginBottom = 56f;

    public float ContentWidth => PageWidth - MarginLeft - MarginRight;
    public float CursorY => _cursorY;
    public float AvailableHeight => PageHeight - MarginBottom - _cursorY;

    private readonly List<StringBuilder> _pages = [];
    private StringBuilder _page = new();
    private float _cursorY = MarginTop;

    public void MoveDown(float distance)
    {
        _cursorY += distance;
    }

    public void SetCursor(float topY)
    {
        _cursorY = topY;
    }

    public void EnsureSpace(float height)
    {
        if (_cursorY + height > PageHeight - MarginBottom)
        {
            NewPage();
        }
    }

    public void NewPage()
    {
        _pages.Add(_page);
        _page = new StringBuilder();
        _cursorY = MarginTop;
    }

    /// <summary>Draws a single line of text at the cursor and advances past it.</summary>
    public void Text(string text, PdfFont font, float size, PdfColor color, float spacingAfter = 3f, float? topY = null)
    {
        if (topY.HasValue && topY.Value != null)
        {
            DrawTextAt(text, font, size, MarginLeft, topY.Value, color);
            return;
        }

        EnsureSpace(size * 1.2f + spacingAfter);
        var top = _cursorY;
        DrawTextAt(text, font, size, MarginLeft, top, color);
        _cursorY = top + size * 1.2f + spacingAfter;
    }

    public void DrawTextAt(string text, PdfFont font, float size, float x, float topY, PdfColor color)
    {
        if (string.IsNullOrEmpty(text)) return;
        AppendText(_page, text, font, size, x, topY, color);
    }

    public void DrawTextRightAligned(string text, PdfFont font, float size, float rightX, float topY, PdfColor color)
    {
        if (string.IsNullOrEmpty(text)) return;
        var width = MeasureText(text, font, size);
        AppendText(_page, text, font, size, rightX - width, topY, color);
    }

    public float MeasureTextWidth(string text, PdfFont font, float size) => MeasureText(text, font, size);

    public float DrawParagraphAt(
        string text,
        PdfFont font,
        float size,
        float x,
        float topY,
        float width,
        PdfColor color,
        float lineSpacing = 1.25f)
    {
        var lines = Wrap(text, font, size, width);
        foreach (var line in lines)
        {
            DrawTextAt(line, font, size, x, topY, color);
            topY += size * lineSpacing;
        }
        return lines.Count * size * lineSpacing;
    }

    /// <summary>Draws a right-aligned line at the cursor height without moving it.</summary>
    public void TextRight(string text, PdfFont font, float size, PdfColor color, float topY)
    {
        DrawTextRightAligned(text, font, size, MarginLeft + ContentWidth, topY, color);
    }

    /// <summary>Draws wrapped text at the cursor and advances past it.</summary>
    public float Paragraph(
        string text,
        PdfFont font,
        float size,
        PdfColor color,
        float spacingAfter = 4f,
        float lineSpacing = 1.35f,
        float? width = null,
        float indent = 0f)
    {
        var lines = Wrap(text, font, size, (width ?? ContentWidth) - indent);
        var height = lines.Count * size * lineSpacing;
        foreach (var line in lines)
        {
            EnsureSpace(size * lineSpacing);
            DrawTextAt(line, font, size, MarginLeft + indent, _cursorY, color);
            _cursorY += size * lineSpacing;
        }
        _cursorY += spacingAfter;
        return height + spacingAfter;
    }

    public float MeasureParagraphHeight(string text, PdfFont font, float size, float lineSpacing = 1.35f, float? width = null)
    {
        var lines = Wrap(text, font, size, width ?? ContentWidth);
        return lines.Count * size * lineSpacing;
    }

    public void FillRect(float x, float topY, float width, float height, PdfColor color)
    {
        if (width <= 0 || height <= 0) return;
        var y = PageHeight - topY - height;
        _page.Append(color.FillOperator).Append(' ')
            .Append(Number(x)).Append(' ').Append(Number(y)).Append(' ')
            .Append(Number(width)).Append(' ').Append(Number(height)).Append(" re f\n");
    }

    public void HorizontalRule(PdfColor? color = null, float thickness = 0.7f, float? topY = null, float spacingAfter = 8f)
    {
        var top = topY ?? _cursorY;
        DrawHorizontalRule(_page, MarginLeft, MarginLeft + ContentWidth, top, color ?? PdfColor.Rule, thickness);
        if (topY == null) _cursorY = top - spacingAfter;
    }

    public void BarChart(
        IReadOnlyList<BarChartItem> items,
        PdfColor barColor,
        float maximum,
        float rowHeight = 25f,
        float barHeight = 6.5f)
    {
        var safeMaximum = maximum <= 0 ? 1 : maximum;
        foreach (var item in items)
        {
            EnsureSpace(rowHeight);
            var labelTop = _cursorY - 3.5f;
            // Long program names must not run into the right-aligned value.
            var valueWidth = MeasureText(item.ValueText, PdfFont.Bold, 9.5f);
            var label = TruncateToWidth(item.Label, PdfFont.Regular, 9.5f, ContentWidth - valueWidth - 14f);
            DrawTextAt(label, PdfFont.Regular, 9.5f, MarginLeft, labelTop, PdfColor.Ink);
            DrawTextRightAligned(item.ValueText, PdfFont.Bold, 9.5f, MarginLeft + ContentWidth, labelTop, PdfColor.Ink);
            var barTop = labelTop + 11f;
            FillRect(MarginLeft, barTop, ContentWidth, barHeight, PdfColor.Track);
            var filled = ContentWidth * Math.Clamp(item.Value / safeMaximum, 0f, 1f);
            if (filled > 0) FillRect(MarginLeft, barTop, filled, barHeight, barColor);
            _cursorY = barTop + barHeight + (rowHeight - barHeight - 11f);
        }
    }

    public void AddFooters(string leftText, string pageTextFormat)
    {
        var pages = _pages.Append(_page).ToArray();
        var ruleTop = PageHeight - MarginBottom + 18;
        for (var index = 0; index < pages.Length; index++)
        {
            var page = pages[index];
            DrawHorizontalRule(page, MarginLeft, MarginLeft + ContentWidth, ruleTop, PdfColor.Rule, 0.6f);
            AppendText(page, leftText, PdfFont.Regular, 8f, MarginLeft, ruleTop + 7f, PdfColor.Muted);
            var pageText = string.Format(CultureInfo.InvariantCulture, pageTextFormat, index + 1, pages.Length);
            var width = MeasureText(pageText, PdfFont.Regular, 8f);
            AppendText(page, pageText, PdfFont.Regular, 8f, MarginLeft + ContentWidth - width, ruleTop + 7f, PdfColor.Muted);
        }
    }

    public byte[] Build()
    {
        _pages.Add(_page);
        _page = new StringBuilder();

        using var output = new MemoryStream();
        var offsets = new List<long>();
        var pageRefs = _pages.Select((_, index) => 7 + index * 2).ToArray();

        void Write(string value)
        {
            var bytes = Encoding.ASCII.GetBytes(value);
            output.Write(bytes, 0, bytes.Length);
        }

        void BeginObject(int number)
        {
            offsets.Add(output.Position);
            Write(number + " 0 obj\n");
        }

        void EndObject() => Write("endobj\n");

        Write("%PDF-1.4\n");

        BeginObject(1);
        Write("<< /Type /Catalog /Pages 2 0 R >>\n");
        EndObject();

        BeginObject(2);
        Write("<< /Type /Pages /Count " + _pages.Count + " /Kids [");
        Write(string.Join(" ", pageRefs.Select(reference => reference + " 0 R")));
        Write("]\n>>\n");
        EndObject();

        var fonts = new (int Number, string BaseFont)[]
        {
            (3, "Helvetica"),
            (4, "Helvetica-Bold"),
            (5, "Helvetica-Oblique")
        };
        foreach (var font in fonts)
        {
            BeginObject(font.Number);
            Write("<< /Type /Font /Subtype /Type1 /BaseFont /" + font.BaseFont + " /Encoding /WinAnsiEncoding >>\n");
            EndObject();
        }

        for (var index = 0; index < _pages.Count; index++)
        {
            var content = _pages[index].ToString();
            BeginObject(6 + index * 2);
            Write("<< /Length " + content.Length + " >>\nstream\n");
            Write(content);
            Write("endstream\n");
            EndObject();

            BeginObject(7 + index * 2);
            Write("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + Number(PageWidth) + " " + Number(PageHeight) + "] ");
            Write("/Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R >> >> ");
            Write("/Contents " + (6 + index * 2) + " 0 R >>\n");
            EndObject();
        }

        var objectCount = 6 + _pages.Count * 2;
        var xrefOffset = output.Position;
        Write("xref\n0 " + objectCount + "\n");
        Write("0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            Write(offset.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
        }
        Write("trailer\n<< /Size " + objectCount + " /Root 1 0 R >>\nstartxref\n" + xrefOffset + "\n%%EOF\n");

        return output.ToArray();
    }

    private static void AppendText(
        StringBuilder target,
        string text,
        PdfFont font,
        float size,
        float x,
        float topY,
        PdfColor color)
    {
        var baseline = PageHeight - topY - size * 0.82f;
        target.Append("BT /").Append(FontKey(font)).Append(' ')
            .Append(Number(size)).Append(" Tf ")
            .Append(color.FillOperator).Append(' ')
            .Append("1 0 0 1 ").Append(Number(x)).Append(' ').Append(Number(baseline)).Append(" Tm (")
            .Append(Escape(Sanitize(text)))
            .Append(") Tj ET\n");
    }

    private static void DrawHorizontalRule(
        StringBuilder target,
        float x1,
        float x2,
        float topY,
        PdfColor color,
        float thickness)
    {
        var y = PageHeight - topY;
        target.Append(color.StrokeOperator).Append(' ')
            .Append(Number(thickness)).Append(" w ")
            .Append(Number(x1)).Append(' ').Append(Number(y)).Append(" m ")
            .Append(Number(x2)).Append(' ').Append(Number(y)).Append(" l S\n");
    }

    private static string FontKey(PdfFont font) => font switch
    {
        PdfFont.Bold => "F2",
        PdfFont.Italic => "F3",
        _ => "F1"
    };

    private static string Number(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    private static string Sanitize(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            builder.Append(character switch
            {
                '\u2018' or '\u2019' => '\'',
                '\u201C' or '\u201D' => '"',
                '\u2013' or '\u2014' => '-',
                '\u2022' or '\u00B7' => '-',
                '\u20B1' => 'P',
                '\u00D7' => 'x',
                '\u2265' => '>',
                '\u2264' => '<',
                '\r' or '\t' => ' ',
                _ when character < 32 => ' ',
                _ when character > 126 => '?',
                _ => character
            });
        }
        return builder.ToString();
    }

    private static List<string> Wrap(string text, PdfFont font, float size, float maxWidth)
    {
        var lines = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) return lines;

        foreach (var rawLine in text.Replace("\r", string.Empty).Split('\n'))
        {
            var words = rawLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                lines.Add(string.Empty);
                continue;
            }

            var current = new StringBuilder();
            foreach (var word in words)
            {
                var candidate = current.Length == 0 ? word : (current + " " + word);
                if (MeasureText(candidate, font, size) <= maxWidth)
                {
                    current.Clear().Append(candidate);
                    continue;
                }

                if (current.Length > 0)
                {
                    lines.Add(current.ToString());
                    current.Clear();
                }

                // A single word longer than the column: split it by characters.
                var oversized = word;
                while (MeasureText(oversized, font, size) > maxWidth && oversized.Length > 1)
                {
                    var take = oversized.Length;
                    while (take > 1 && MeasureText(oversized[..take], font, size) > maxWidth)
                    {
                        take--;
                    }
                    lines.Add(oversized[..take]);
                    oversized = oversized[take..];
                }
                current.Append(oversized);
            }

            if (current.Length > 0) lines.Add(current.ToString());
        }

        return lines;
    }

    private static string TruncateToWidth(string text, PdfFont font, float size, float maxWidth)
    {
        if (string.IsNullOrEmpty(text) || MeasureText(text, font, size) <= maxWidth) return text;
        var shortened = text.TrimEnd();
        while (shortened.Length > 1 && MeasureText(shortened + "...", font, size) > maxWidth)
        {
            shortened = shortened[..^1].TrimEnd();
        }
        return shortened + "...";
    }

    private static float MeasureText(string text, PdfFont font, float size)
    {
        var widths = font == PdfFont.Bold ? HelveticaBoldWidths : HelveticaWidths;
        var total = 0;
        foreach (var character in Sanitize(text))
        {
            total += character >= ' ' && character <= '~'
                ? widths[character - ' ']
                : widths['?' - ' '];
        }
        return total * size / 1000f;
    }

    // Advance widths (per 1000 units) for the standard Helvetica faces, ASCII 32-126.
    private static readonly int[] HelveticaWidths =
    [
        278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278,
        556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,
        1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778,
        667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,
        333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556,
        556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584
    ];

    private static readonly int[] HelveticaBoldWidths =
    [
        278, 333, 474, 556, 556, 889, 722, 278, 333, 333, 389, 584, 278, 333, 278, 278,
        556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 333, 333, 584, 584, 584, 611,
        975, 722, 722, 722, 722, 667, 611, 778, 722, 278, 556, 722, 611, 833, 722, 778,
        667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 333, 278, 333, 584, 556,
        333, 556, 611, 556, 556, 556, 333, 611, 611, 278, 278, 556, 278, 889, 611, 611,
        611, 611, 389, 556, 333, 611, 556, 778, 556, 556, 500, 389, 280, 389, 584
    ];
}

public sealed record BarChartItem(string Label, float Value, string ValueText);
