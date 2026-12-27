namespace MunPath.Services.Admin;

/// <summary>Classifies directory institutions for the admin school filter.</summary>
public static class SchoolTypeCatalog
{
    public const string College = "College";
    public const string HighSchool = "High school";
    public const string Other = "Other";

    private static readonly IReadOnlySet<string> CollegeSchools =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Christ the King College of Science and Technology",
            "Colegio de Muntinlupa",
            "FEU Alabang",
            "International Electronics and Technical Institute (IETI) – Alabang",
            "Lyceum of Alabang",
            "Pamantasan ng Lungsod ng Muntinlupa (PLMun)",
            "Saint Bernadette College of Alabang",
            "San Beda College Alabang",
            "San Beda College – Alabang",
            "South Mansfield College",
            "STI College Alabang",
            "West Bay College"
        };

    public static IReadOnlyList<string> Types => [College, HighSchool, Other];

    public static string Get(string schoolName) =>
        string.Equals(schoolName, "Other School (Outside Muntinlupa City)", StringComparison.OrdinalIgnoreCase)
            ? Other
            : CollegeSchools.Contains(schoolName)
                ? College
                : HighSchool;
}
