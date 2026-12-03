using System.Text.Json;

namespace MunPath.Services.Admin;

/// <summary>
/// Serializes chart labels and series into an HTML-attribute-safe JSON string, so a
/// Razor view can hand real data to the chart script without inline scripts.
/// </summary>
public static class AdminChartData
{
    public static string Attr(object? value)
    {
        var json = JsonSerializer.Serialize(value);
        return json
            .Replace("&", "&amp;")
            .Replace("\"", "&quot;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }
}
