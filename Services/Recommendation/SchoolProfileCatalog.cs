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
            ["APEC Schools"] = new(
                "1 Manila South Road, Muntinlupa City, Metro Manila",
                "https://apecschools.edu.ph"),
            ["Christ the King College of Science and Technology"] = new(
                "Jayson Building, 12 National Highway, Putatan, Muntinlupa City, Metro Manila",
                "https://www.christtheking.edu.ph"),
            ["Cupang Senior High School"] = new(
                "Harmony Ville, Purok 3, Barangay Cupang, Muntinlupa City, Metro Manila",
                "https://deped-muntinlupa.com/public-schools/"),
            ["De La Salle Santiago Zobel"] = new(
                "University Avenue, Ayala Alabang Village, Muntinlupa City, Metro Manila 1780",
                "https://www.dlszobel.edu.ph"),
            ["Pamantasan ng Lungsod ng Muntinlupa (PLMun)"] = new(
                "University Road, NBP Reservation, Barangay Poblacion, Muntinlupa City, Metro Manila 1776",
                "https://www.plmun.edu.ph"),
            ["Colegio de Muntinlupa"] = new(
                "Mayor J. Posadas Avenue, Barangay Sucat, Muntinlupa City, Metro Manila 1770",
                "https://cdm.edu.ph"),
            ["San Beda College – Alabang"] = new(
                "8 Don Manolo Boulevard, Muntinlupa City, Metro Manila 1770",
                "https://sanbeda-alabang.edu.ph"),
            ["San Beda College Alabang"] = new(
                "8 Don Manolo Boulevard, Alabang Hills Village, Cupang, Muntinlupa City, Metro Manila",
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
            ["Muntinlupa National High School"] = new(
                "Type C, NBP Reservation, Barangay Poblacion, Muntinlupa City, Metro Manila",
                "https://deped-muntinlupa.com/public-schools/"),
            ["Muntinlupa Science High School"] = new(
                "999 Buendia Street, Barangay Tunasan, Muntinlupa City, Metro Manila 1773",
                "https://deped-muntinlupa.com/public-schools/"),
            ["PAREF Southridge School"] = new(
                "Hillsborough Alabang, West Service Road, Barangay Cupang, Muntinlupa City, Metro Manila 1771",
                "https://parefsouthridge.edu.ph"),
            ["PAREF Woodrose School"] = new(
                "Acacia Avenue, Ayala Alabang, Muntinlupa City, Metro Manila 1780",
                "https://parefwoodrose.edu.ph"),
            ["South Crest School"] = new(
                "Block 5 Lot 7 Roman Cruz Avenue, Soldiers' Hills Village, Putatan, Muntinlupa City, Metro Manila",
                "https://www.south-crest.org"),
            ["Santo Niño School of Muntinlupa"] = new(
                "Block 1 Lot 6 Phase I, Sto. Niño Village, Tunasan, Muntinlupa City, Metro Manila",
                "https://www.facebook.com/stoninoschoolofmuntinlupacity"),
            ["Sucat Senior High School"] = new(
                "Meralco Road, Purok 1, Barangay Sucat, Muntinlupa City, Metro Manila",
                "https://deped-muntinlupa.com/public-schools/"),
            ["Tunasan National High School"] = new(
                "Centennial Avenue, Laguerta, Barangay Tunasan, Muntinlupa City, Metro Manila",
                "https://deped-muntinlupa.com/public-schools/"),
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
