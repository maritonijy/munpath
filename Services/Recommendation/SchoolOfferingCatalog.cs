namespace MunPath.Services.Recommendation;

public sealed record SchoolOffering(string School, string Sector);

/// <summary>Program availability transcribed from PROGRAMS-IN-MUNTINLUPA.docx.</summary>
public static class SchoolOfferingCatalog
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<SchoolOffering>> Offerings =
        new Dictionary<string, IReadOnlyList<SchoolOffering>>(StringComparer.OrdinalIgnoreCase)
        {
            ["BSA"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)"), Private("Lyceum of Alabang"), Private("FEU Alabang"), Private("West Bay College")],
            ["ACT"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)"), Private("IETI College Alabang"), Private("STI College Alabang"), Private("Samson College of Science and Technology – Alabang")],
            ["BEED"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)"), Private("Lyceum of Alabang"), Private("Saint Bernadette College of Alabang")],
            ["BSBA"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)"), Private("Lyceum of Alabang"), Private("Saint Bernadette College of Alabang"), Private("West Bay College")],
            ["BSED"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)"), Private("Lyceum of Alabang"), Private("Saint Bernadette College of Alabang")],
            ["COMM"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)"), Private("West Bay College"), Private("Samson College of Science and Technology – Alabang")],
            ["CRIM"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)"), Private("Lyceum of Alabang")],
            ["CS"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)"), Private("Lyceum of Alabang"), Private("FEU Alabang"), Private("STI College Alabang"), Private("Samson College of Science and Technology – Alabang")],
            ["IT"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)"), Private("Lyceum of Alabang"), Private("FEU Alabang"), Private("Saint Bernadette College of Alabang"), Private("IETI College Alabang"), Private("STI College Alabang")],
            ["POLSCI"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)")],
            ["PSYCH"] = [Public("Pamantasan ng Lungsod ng Muntinlupa (PLMun)"), Private("Lyceum of Alabang"), Private("FEU Alabang"), Private("San Beda College – Alabang")],
            ["ARCH"] = [Public("Colegio de Muntinlupa")],
            ["CE"] = [Public("Colegio de Muntinlupa")],
            ["CPE"] = [Public("Colegio de Muntinlupa")],
            ["EE"] = [Public("Colegio de Muntinlupa")],
            ["ECE"] = [Public("Colegio de Muntinlupa")],
            ["ENVE"] = [Public("Colegio de Muntinlupa")],
            ["IE"] = [Public("Colegio de Muntinlupa")],
            ["ME"] = [Public("Colegio de Muntinlupa")],
            ["MICRO"] = [Public("Colegio de Muntinlupa")],
            ["RAIL"] = [Public("Colegio de Muntinlupa")]
        };

    public static IReadOnlyList<SchoolOffering> Get(string programCode) =>
        Offerings.TryGetValue(ProgramDisplayCatalog.Normalize(programCode), out var schools) ? schools : [];

    public static IReadOnlyDictionary<string, IReadOnlyList<SchoolOffering>> GetAll() => Offerings;

    private static SchoolOffering Public(string name) => new(name, "Public");
    private static SchoolOffering Private(string name) => new(name, "Private");
}
