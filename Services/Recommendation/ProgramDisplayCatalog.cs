namespace MunPath.Services.Recommendation;

/// <summary>
/// Program codes the model can recommend and the names students see.
/// "ACCT" was the provisional accountancy code; it is kept only as a legacy alias so
/// assessments saved before the rename still resolve to the same program.
/// </summary>
public static class ProgramDisplayCatalog
{
    public const string Accountancy = "BSA";

    // These codes remain in the model metadata so older assessment records and the
    // trained model keep their label indexes, but they are not current first-year
    // offerings in the public Muntinlupa college catalog.
    private static readonly IReadOnlySet<string> HiddenFromPublicCatalog =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "MICRO", "RAIL" };

    private static readonly IReadOnlyDictionary<string, string> Names =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["BSA"] = "Bachelor of Science in Accountancy (BSA)",
            ["ACT"] = "Associate in Computer Technology (ACT)",
            ["BEED"] = "Bachelor of Elementary Education (BEEd)",
            ["BSBA"] = "Bachelor of Science in Business Administration (BSBA)",
            ["BSED"] = "Bachelor of Secondary Education (BSEd)",
            ["COMM"] = "Bachelor of Arts in Communication (BA Communication)",
            ["CRIM"] = "Bachelor of Science in Criminology (BS Criminology)",
            ["CS"] = "Bachelor of Science in Computer Science (BSCS)",
            ["IT"] = "Bachelor of Science in Information Technology (BSIT)",
            ["POLSCI"] = "Bachelor of Arts in Political Science (BA Political Science)",
            ["PSYCH"] = "Psychology (BA Psychology / BS Psychology)",
            ["ARCH"] = "Bachelor of Science in Architecture (BS Arch)",
            ["CE"] = "Bachelor of Science in Civil Engineering (BSCE)",
            ["CPE"] = "Bachelor of Science in Computer Engineering (BSCpE)",
            ["EE"] = "Bachelor of Science in Electrical Engineering (BSEE)",
            ["ECE"] = "Bachelor of Science in Electronics Engineering (BSECE)",
            ["ENVE"] = "Bachelor of Science in Environmental and Sanitary Engineering (BS EnSE)",
            ["IE"] = "Bachelor of Science in Industrial Engineering (BSIE)",
            ["ME"] = "Bachelor of Science in Mechanical Engineering (BSME)",
            ["MICRO"] = "Bachelor of Science in Microelectronics Engineering (BS MicroE)",
            ["RAIL"] = "Bachelor of Science in Railway Engineering Management",
            ["PAD"] = "Bachelor of Public Administration (BPA)",
            ["BSMA"] = "Bachelor of Science in Management Accounting (BSMA)",
            ["BSISM"] = "Bachelor of Science in Industrial Security Management (BSISM)",
            ["BSW"] = "Bachelor of Science in Social Work (BSSW)",
            ["BSAIS"] = "Bachelor of Science in Accounting Information Systems (BSAIS)",
            ["BSENT"] = "Bachelor of Science in Entrepreneurship (BS Entrep)",
            ["BSLM"] = "Bachelor of Science in Legal Management (BSLM)",
            ["BAIS"] = "Bachelor of Arts in International Studies (BAIS)",
            ["BSTM"] = "Bachelor of Science in Tourism Management (BSTM)",
            ["BSHM"] = "Bachelor of Science in Hospitality Management (BSHM)",
            ["BSCA"] = "Bachelor of Science in Customs Administration (BSCA)",
            ["BSREM"] = "Bachelor of Science in Real Estate Management (BS REM)",
            ["BTVTED"] = "Bachelor of Technical-Vocational Teacher Education (BTVTEd)",
            ["BSOA"] = "Bachelor of Science in Office Administration (BSOA)",
            ["BECED"] = "Bachelor of Early Childhood Education (BECEd)",
            ["BSNED"] = "Bachelor of Special Needs Education (BSNEd)"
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

    public static bool IsVisibleToIncomingFirstYear(string programCode) =>
        !HiddenFromPublicCatalog.Contains(Normalize(programCode));

    public static IReadOnlyList<KeyValuePair<string, string>> GetAll() =>
        Names
            .Where(entry => IsVisibleToIncomingFirstYear(entry.Key))
            .OrderBy(entry => entry.Value, StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
