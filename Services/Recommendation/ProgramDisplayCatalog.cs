namespace MunPath.Services.Recommendation;

/// <summary>
/// Program codes the model can recommend and the names students see.
/// "ACCT" was the provisional accountancy code; it is kept only as a legacy alias so
/// assessments saved before the rename still resolve to the same program.
/// </summary>
public static class ProgramDisplayCatalog
{
    public const string Accountancy = "BSA";

    // Engineering is one recommendation, not seven near-identical ones. The separate
    // engineering degrees that Muntinlupa colleges list are specializations under this
    // code, and the old degree codes remain aliases so assessments saved before the
    // merge still resolve to a program.
    public const string Engineering = "ENGR";

    public static readonly IReadOnlySet<string> EngineeringSpecializations =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CE", "CPE", "EE", "ECE", "ENVE", "IE", "ME", "MICRO", "RAIL"
        };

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
            ["ENGR"] = "Engineering (Civil Engineering – BSCE, Computer Engineering – BSCpE, Electrical Engineering – BSEE, Electronics Engineering – BSECE, Environmental and Sanitary Engineering – BS EnSE, Industrial Engineering – BSIE, Mechanical Engineering – BSME)",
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

    /// <summary>Maps legacy and merged codes onto the code the programme is now stored and displayed under.</summary>
    public static string Normalize(string programCode)
    {
        if (string.Equals(programCode, "ACCT", StringComparison.OrdinalIgnoreCase))
            return Accountancy;

        return EngineeringSpecializations.Contains(programCode) ? Engineering : programCode;
    }

    public static string GetName(string programCode) =>
        Names.TryGetValue(Normalize(programCode), out var name)
            ? name
            : programCode.ToUpperInvariant();

    public static IReadOnlyList<KeyValuePair<string, string>> GetAll() =>
        Names
            .OrderBy(entry => entry.Value, StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
