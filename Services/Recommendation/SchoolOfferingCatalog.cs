namespace MunPath.Services.Recommendation;

/// <summary>
/// A school that lists a program. <paramref name="Detail"/> carries the majors or
/// specializations named in the institution's published program list, when given.
/// </summary>
public sealed record SchoolOffering(string School, string Sector, string? Detail = null);

/// <summary>An engineering degree grouped under the single Engineering program.</summary>
public sealed record EngineeringDegree(
    string Code,
    string Name,
    string ShortName,
    IReadOnlyList<SchoolOffering> Institutions);

/// <summary>
/// Program availability transcribed from PROGRAMS-IN-MUNTINLUPA.docx and the
/// published first-year program lists of the Muntinlupa City institutions.
/// </summary>
public static class SchoolOfferingCatalog
{
    private const string Plmun = "Pamantasan ng Lungsod ng Muntinlupa (PLMun)";
    private const string Cdm = "Colegio de Muntinlupa";
    private const string SanBeda = "San Beda College – Alabang";
    private const string Feu = "FEU Alabang";
    private const string Lyceum = "Lyceum of Alabang";
    private const string Sti = "STI College Alabang";
    private const string Bernadette = "Saint Bernadette College of Alabang";
    private const string Mansfield = "South Mansfield College";
    private const string WestBay = "West Bay College";
    private const string Ieti = "International Electronics and Technical Institute (IETI) – Alabang";

    // The degrees grouped under the Engineering umbrella. This is the single source of
    // truth for which institution lists which engineering degree; the Engineering
    // offering rows are derived from it.
    private static readonly IReadOnlyList<EngineeringDegree> EngineeringDegreeList =
    [
        new("CE", "Bachelor of Science in Civil Engineering", "BSCE", [Public(Cdm)]),
        new("CPE", "Bachelor of Science in Computer Engineering", "BSCpE", [Public(Cdm), Private(Lyceum), Private(SanBeda)]),
        new("EE", "Bachelor of Science in Electrical Engineering", "BSEE", [Public(Cdm)]),
        new("ECE", "Bachelor of Science in Electronics Engineering", "BSECE", [Public(Cdm), Private(SanBeda)]),
        new("ENVE", "Bachelor of Science in Environmental and Sanitary Engineering", "BS EnSE", [Public(Cdm)]),
        new("IE", "Bachelor of Science in Industrial Engineering", "BSIE", [Public(Cdm), Private(Lyceum), Private(SanBeda)]),
        new("ME", "Bachelor of Science in Mechanical Engineering", "BSME", [Public(Cdm)])
    ];

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<SchoolOffering>> Offerings =
        new Dictionary<string, IReadOnlyList<SchoolOffering>>(StringComparer.OrdinalIgnoreCase)
        {
            ["BSA"] = [
                Public(Plmun), Private(Feu), Private(Lyceum), Private(SanBeda)
            ],
            ["ACT"] = [
                Public(Plmun), Private(Ieti), Private(Sti)
            ],
            ["BEED"] = [
                Public(Plmun), Private(Lyceum), Private(Bernadette)
            ],
            ["BSBA"] = [
                Public(Plmun, "Majors: Human Resource Development Management, Marketing Management, Operations Management"),
                Private(Lyceum, "Majors: Marketing Management, Financial Management, Human Resource Development Management"),
                Private(SanBeda, "Majors: Financial Management, Human Resource Management, Marketing Management"),
                Private(Bernadette, "Majors: Management, Marketing Management"),
                Private(WestBay)
            ],
            ["BSED"] = [
                Public(Plmun, "Bachelor of Secondary Education (BSEd), major in Science, English, or Social Science"),
                Private(Lyceum, "Bachelor of Secondary Education (BSEd), majors in English, Filipino, or Mathematics"),
                Private(SanBeda, "Bachelor of Secondary Education (BSEd), majors in English, Mathematics, or Sciences"),
                Private(Bernadette, "Bachelor of Secondary Education (BSE), majors in English or Music Education")
            ],
            ["COMM"] = [
                Public(Plmun, "Bachelor of Arts in Communication (BA Communication)"),
                Private(SanBeda, "Bachelor of Arts in Communication and Media Studies")
            ],
            ["CRIM"] = [
                Public(Plmun), Private(Lyceum)
            ],
            ["CS"] = [
                Public(Plmun), Private(Feu), Private(Lyceum), Private(Sti)
            ],
            ["IT"] = [
                Public(Plmun), Private(Feu), Private(Ieti), Private(Lyceum), Private(Bernadette),
                Private(Mansfield), Private(Sti)
            ],
            ["POLSCI"] = [
                Public(Plmun)
            ],
            ["PSYCH"] = [
                Public(Plmun, "Bachelor of Science in Psychology (BS Psychology)"),
                Private(Feu, "Bachelor of Science in Psychology (BS Psychology)"),
                Private(Lyceum, "Bachelor of Science in Psychology (BS Psychology)"),
                Private(SanBeda, "Bachelor of Arts in Psychology and Bachelor of Science in Psychology")
            ],
            ["ARCH"] = [Public(Cdm)],
            ["ENGR"] = BuildEngineeringOfferings(),

            // First-year programs added with the expanded Muntinlupa institution directory.
            ["PAD"] = [Public(Plmun)],
            ["BSMA"] = [Public(Plmun)],
            ["BSISM"] = [Public(Plmun)],
            ["BSW"] = [Public(Plmun)],
            ["BSAIS"] = [Private(SanBeda)],
            ["BSENT"] = [Private(SanBeda)],
            ["BSLM"] = [Private(SanBeda)],
            ["BAIS"] = [Private(SanBeda, "Tourism, Asia Pacific Studies, Philippine Government and External Relations")],
            ["BSTM"] = [Private(Feu), Private(Lyceum), Private(Sti)],
            ["BSHM"] = [
                Private(Lyceum), Private(Bernadette, "Hotel and Restaurant Management"),
                Private(Mansfield), Private(Sti)
            ],
            ["BSCA"] = [Private(Lyceum)],
            ["BSREM"] = [Private(Lyceum)],
            ["BTVTED"] = [Private(Lyceum)],
            ["BSOA"] = [Private(Bernadette)],
            ["BECED"] = [Private(SanBeda)],
            ["BSNED"] = [Private(SanBeda)]
        };

    public static IReadOnlyList<SchoolOffering> Get(string programCode) =>
        Offerings.TryGetValue(ProgramDisplayCatalog.Normalize(programCode), out var schools) ? schools : [];

    public static IReadOnlyDictionary<string, IReadOnlyList<SchoolOffering>> GetAll() => Offerings;

    /// <summary>The engineering degrees behind the Engineering program, each with its schools.</summary>
    public static IReadOnlyList<EngineeringDegree> GetEngineeringDegrees() => EngineeringDegreeList;

    private static IReadOnlyList<SchoolOffering> BuildEngineeringOfferings() =>
        EngineeringDegreeList
            .SelectMany(degree => degree.Institutions.Select(institution => (Degree: degree, Institution: institution)))
            .GroupBy(entry => entry.Institution.School, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First().Institution with
            {
                Detail = string.Join(", ", group.Select(entry => entry.Degree.ShortName))
            })
            .ToArray();

    private static SchoolOffering Public(string name, string? detail = null) => new(name, "Public", detail);
    private static SchoolOffering Private(string name, string? detail = null) => new(name, "Private", detail);
}
