namespace MunPath.Services.Recommendation;

public sealed record SchoolOffering(string School, string Sector);

/// <summary>Program availability transcribed from PROGRAMS-IN-MUNTINLUPA.docx.</summary>
public static class SchoolOfferingCatalog
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<SchoolOffering>> Offerings =
        new Dictionary<string, IReadOnlyList<SchoolOffering>>(StringComparer.OrdinalIgnoreCase)
        {
            ["BSA"] = [Public("PLMUN"), Private("Lyceum of Alabang"), Private("FEU Alabang"), Private("West Bay College")],
            ["ACT"] = [Public("PLMUN"), Private("IETI College Alabang"), Private("STI College Alabang"), Private("Samson College of Science and Technology – Alabang")],
            ["BEED"] = [Public("PLMUN"), Private("Lyceum of Alabang"), Private("Saint Bernadette College of Alabang")],
            ["BSBA"] = [Public("PLMUN"), Private("Lyceum of Alabang"), Private("Saint Bernadette College of Alabang"), Private("West Bay College")],
            ["BSED"] = [Public("PLMUN"), Private("Lyceum of Alabang"), Private("Saint Bernadette College of Alabang")],
            ["COMM"] = [Public("PLMUN"), Private("West Bay College"), Private("Samson College of Science and Technology – Alabang")],
            ["CRIM"] = [Public("PLMUN"), Private("Lyceum of Alabang")],
            ["CS"] = [Public("PLMUN"), Private("Lyceum of Alabang"), Private("FEU Alabang"), Private("STI College Alabang"), Private("Samson College of Science and Technology – Alabang")],
            ["IT"] = [Public("PLMUN"), Private("Lyceum of Alabang"), Private("FEU Alabang"), Private("Saint Bernadette College of Alabang"), Private("IETI College Alabang"), Private("STI College Alabang")],
            ["POLSCI"] = [Public("PLMUN")],
            ["PSYCH"] = [Public("PLMUN"), Private("Lyceum of Alabang"), Private("FEU Alabang"), Private("San Beda College – Alabang")]
        };

    public static IReadOnlyList<SchoolOffering> Get(string programCode) =>
        Offerings.TryGetValue(ProgramDisplayCatalog.Normalize(programCode), out var schools) ? schools : [];

    private static SchoolOffering Public(string name) => new(name, "Public");
    private static SchoolOffering Private(string name) => new(name, "Private");
}
