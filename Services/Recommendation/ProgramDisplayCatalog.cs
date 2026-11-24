namespace MunPath.Services.Recommendation;

/// <summary>
/// Program codes the model can recommend and the names students see.
/// "ACCT" was the provisional accountancy code; it is kept only as a legacy alias so
/// assessments saved before the rename still resolve to the same program.
/// </summary>
public static class ProgramDisplayCatalog
{
    public const string Accountancy = "BSA";

    private static readonly IReadOnlyDictionary<string, string> Names =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["BSA"] = "Bachelor of Science in Accountancy (BSA)",
            ["ACT"] = "Associate in Computer Technology",
            ["BEED"] = "Bachelor of Elementary Education",
            ["BSBA"] = "BS Business Administration",
            ["BSED"] = "Bachelor of Secondary Education",
            ["COMM"] = "Communication",
            ["CRIM"] = "Criminology",
            ["CS"] = "Computer Science",
            ["IT"] = "Information Technology",
            ["POLSCI"] = "Political Science",
            ["PSYCH"] = "Psychology",
            ["ARCH"] = "Bachelor of Science in Architecture (BS Arch)",
            ["CE"] = "Bachelor of Science in Civil Engineering (BSCE)",
            ["CPE"] = "Bachelor of Science in Computer Engineering (BSCpE)",
            ["EE"] = "Bachelor of Science in Electrical Engineering (BSEE)",
            ["ECE"] = "Bachelor of Science in Electronics Engineering (BSECE)",
            ["ENVE"] = "Bachelor of Science in Environmental and Sanitary Engineering (BS EnSE)",
            ["IE"] = "Bachelor of Science in Industrial Engineering (BSIE)",
            ["ME"] = "Bachelor of Science in Mechanical Engineering (BSME)",
            ["MICRO"] = "Bachelor of Science in Microelectronics Engineering (BS MicroE)",
            ["RAIL"] = "Bachelor of Science in Railway Engineering Management (BSREM)"
        };

    /// <summary>Maps legacy codes onto the code the programme is now stored and displayed under.</summary>
    public static string Normalize(string programCode) =>
        string.Equals(programCode, "ACCT", StringComparison.OrdinalIgnoreCase)
            ? Accountancy
            : programCode;

    public static string GetName(string programCode) =>
        Names.TryGetValue(Normalize(programCode), out var name)
            ? name
            : programCode.ToUpperInvariant();

    public static IReadOnlyList<KeyValuePair<string, string>> GetAll() =>
        Names.OrderBy(entry => entry.Value, StringComparer.OrdinalIgnoreCase).ToArray();
}
