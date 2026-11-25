namespace MunPath.Services.Recommendation;

/// <summary>Published campus address and website for a Muntinlupa City institution.</summary>
public sealed record SchoolProfile(string? Address, string? Website);

/// <summary>
/// Contact details as published by each institution. Details are omitted when
/// they have not been verified, rather than guessed.
/// </summary>
public static class SchoolProfileCatalog
{
    private static readonly IReadOnlyDictionary<string, SchoolProfile> Profiles =
        new Dictionary<string, SchoolProfile>(StringComparer.OrdinalIgnoreCase)
        {
            ["Pamantasan ng Lungsod ng Muntinlupa (PLMun)"] = new(
                "University Road, NBP Reservation, Barangay Poblacion, Muntinlupa City, Metro Manila 1776",
                "https://www.plmun.edu.ph"),
            ["Colegio de Muntinlupa"] = new(
                "Mayor J. Posadas Avenue, Barangay Sucat, Muntinlupa City, Metro Manila 1770",
                "https://cdm.edu.ph"),
            ["San Beda College – Alabang"] = new(
                "8 Don Manolo Boulevard, Muntinlupa City, Metro Manila 1770",
                "https://sanbeda-alabang.edu.ph"),
            ["FEU Alabang"] = new(
                "Corporate Woods corner South Corporate Avenues, Wood District, Filinvest City, Alabang, Muntinlupa City, Metro Manila 1781",
                "https://feualabang.edu.ph"),
            ["Lyceum of Alabang"] = new(
                "Main Building, Km. 30 National Road, Barangay Tunasan, Muntinlupa City, Metro Manila",
                "https://lyceumalabang.edu.ph"),
            ["STI College Alabang"] = new(
                "Interior Montillano Street, Barangay Alabang, Muntinlupa City, Metro Manila 1799",
                "https://www.sti.edu/campuses/alabang"),
            ["Saint Bernadette College of Alabang"] = new(
                "Km. 23.6 East Service Road, Barangay Alabang, Muntinlupa City, Metro Manila",
                "https://sbca.edu.ph"),
            ["South Mansfield College"] = new(
                "Soldiers Hills Street, Muntinlupa City, Metro Manila",
                "https://smc.edu.ph"),
            ["West Bay College"] = new(
                "Ilaya Street, Alabang, Muntinlupa City, 1770",
                "https://www.wbc.edu.ph"),
            ["International Electronics and Technical Institute (IETI) – Alabang"] = new(
                "5 T. Molina Street, Alabang, Muntinlupa City, Metro Manila",
                "https://ieti.edu.ph")
        };

    public static SchoolProfile? Get(string school) =>
        Profiles.TryGetValue(school, out var profile) ? profile : null;
}
