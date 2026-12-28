using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Admin;
using MunPath.Services.Recommendation;

namespace MunPath.Services.Admin;

/// <summary>
/// Puts the published Muntinlupa school list and the baseline descriptive program
/// information into the database once. Nothing is overwritten: an administrator's
/// later edits survive every restart.
/// </summary>
public static class AdminSeeder
{
    private static readonly (string Name, string Sector)[] Schools =
    [
        ("APEC Schools", "Private"),
        ("Christ the King College of Science and Technology", "Private"),
        ("Colegio de Muntinlupa", "Private"),
        ("Cupang Senior High School", "Public"),
        ("De La Salle Santiago Zobel", "Private"),
        ("FEU Alabang", "Private"),
        ("Lyceum of Alabang", "Private"),
        ("Muntinlupa National High School", "Public"),
        ("Muntinlupa Science High School", "Public"),
        ("Pamantasan ng Lungsod ng Muntinlupa (PLMun)", "Public"),
        ("PAREF Southridge School", "Private"),
        ("PAREF Woodrose School", "Private"),
        ("San Beda College Alabang", "Private"),
        ("Santo Niño School of Muntinlupa", "Private"),
        ("Saint Bernadette College of Alabang", "Private"),
        ("South Crest School", "Private"),
        ("South Mansfield College", "Private"),
        ("STI College Alabang", "Private"),
        ("Sucat Senior High School", "Public"),
        ("Tunasan National High School", "Public"),
        ("West Bay College", "Private"),
        ("International Electronics and Technical Institute (IETI) – Alabang", "Private"),
        ("Other School (Outside Muntinlupa City)", "Other")
    ];

    public static async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken = default)
    {
        await NormalizeDemoEmailDomainsAsync(db, cancellationToken);

        var existingSchools = await db.Schools.ToListAsync(cancellationToken);
        var existingByName = existingSchools.ToDictionary(
            school => school.Name,
            StringComparer.OrdinalIgnoreCase);

        foreach (var (name, sector) in Schools)
        {
            var profile = SchoolProfileCatalog.Get(name);

            if (existingByName.TryGetValue(name, out var existing))
            {
                var changed = false;
                if (profile is not null && string.IsNullOrWhiteSpace(existing.Address) && !string.IsNullOrWhiteSpace(profile.Address))
                {
                    existing.Address = profile.Address;
                    changed = true;
                }

                if (profile is not null && string.IsNullOrWhiteSpace(existing.Website) && !string.IsNullOrWhiteSpace(profile.Website))
                {
                    existing.Website = profile.Website;
                    changed = true;
                }

                if (changed) existing.UpdatedAtUtc = DateTime.UtcNow;
                continue;
            }

            db.Schools.Add(new SchoolModel
            {
                Name = name,
                Sector = sector,
                Address = profile?.Address,
                Website = profile?.Website,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }

        var existingProfiles = await db.ProgramProfiles
            .Select(profile => profile.ProgramCode)
            .ToListAsync(cancellationToken);
        var knownPrograms = existingProfiles.ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var program in ProgramDisplayCatalog.GetAll())
        {
            if (knownPrograms.Contains(program.Key)) continue;
            var information = ProgramInformationCatalog.Get(program.Key);
            db.ProgramProfiles.Add(new ProgramProfileModel
            {
                ProgramCode = program.Key,
                Description = information.MainFocus,
                TypicalDuration = information.TypicalDuration,
                CareerPaths = string.Join(Environment.NewLine, information.CareerPaths),
                UpdatedAtUtc = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        await SeedSchoolProgramOfferingsAsync(db, cancellationToken);
    }

    private static async Task SeedSchoolProgramOfferingsAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        if (await db.SchoolProgramOfferings.AnyAsync(cancellationToken)) return;

        var schools = await db.Schools.ToListAsync(cancellationToken);
        var schoolsByKey = schools.ToDictionary(school => SchoolKey(school.Name), StringComparer.OrdinalIgnoreCase);
        var now = DateTime.UtcNow;
        var offerings = new List<SchoolProgramOfferingModel>();

        foreach (var program in SchoolOfferingCatalog.GetAll())
        {
            foreach (var offering in program.Value)
            {
                if (!schoolsByKey.TryGetValue(SchoolKey(offering.School), out var school)) continue;

                offerings.Add(new SchoolProgramOfferingModel
                {
                    SchoolId = school.Id,
                    ProgramCode = ProgramDisplayCatalog.Normalize(program.Key),
                    Detail = offering.Detail,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                });
            }
        }

        db.SchoolProgramOfferings.AddRange(offerings
            .GroupBy(offering => new { offering.SchoolId, offering.ProgramCode })
            .Select(group => group.First()));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static string SchoolKey(string value) =>
        new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private static async Task NormalizeDemoEmailDomainsAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        const string oldDomain = "@munpath.demo";
        const string newDomain = "@gmail.com";

        var demoUsers = await db.Users
            .Where(user => EF.Functions.ILike(user.Email, "%@munpath.demo"))
            .ToListAsync(cancellationToken);

        foreach (var user in demoUsers)
        {
            var localPart = user.Email[..^oldDomain.Length];
            user.Email = localPart + newDomain;
        }
    }
}
