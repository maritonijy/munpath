using System.Text.RegularExpressions;

namespace MunPath.Services.Recommendation;

public sealed record PublicCollegeProgram(string Code, string Name, string? Detail);

public sealed record PublicCollege(
    string Slug,
    string Name,
    string Sector,
    string? Address,
    string? Website,
    IReadOnlyList<PublicCollegeProgram> Programs);

public sealed record PublicProgram(
    string Code,
    string Name,
    ProgramInformation Information,
    IReadOnlyList<SchoolOffering> Institutions);

public sealed record PublicProgramRecommendation(
    string Code,
    string Name,
    float Score,
    ProgramInformation Information,
    IReadOnlyList<SchoolOffering> Institutions);

/// <summary>Public directory projections built only from MunPath's existing catalogs.</summary>
public static class PublicCollegeCatalog
{
    public static IReadOnlyList<PublicCollege> GetColleges()
    {
        return SchoolOfferingCatalog.GetAll()
            .SelectMany(program => program.Value.Select(school => new
            {
                ProgramCode = ProgramDisplayCatalog.Normalize(program.Key),
                School = school
            }))
            .GroupBy(entry => entry.School.School, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var profile = SchoolProfileCatalog.Get(group.Key);
                return new PublicCollege(
                    ToSlug(group.Key),
                    group.Key,
                    group.First().School.Sector,
                    profile?.Address,
                    profile?.Website,
                    group.GroupBy(entry => entry.ProgramCode, StringComparer.OrdinalIgnoreCase)
                        .Select(programGroup => new PublicCollegeProgram(
                            ProgramDisplayCatalog.Normalize(programGroup.Key),
                            ProgramDisplayCatalog.GetName(programGroup.Key),
                            programGroup.Select(entry => entry.School.Detail)
                                .FirstOrDefault(detail => !string.IsNullOrWhiteSpace(detail))))
                        .OrderBy(program => program.Name, StringComparer.OrdinalIgnoreCase)
                        .ToArray());
            })
            .ToArray();
    }

    public static IReadOnlyList<PublicProgram> GetPrograms()
    {
        return ProgramDisplayCatalog.GetAll()
            .Select(entry => new PublicProgram(
                entry.Key,
                entry.Value,
                ProgramInformationCatalog.Get(entry.Key),
                SchoolOfferingCatalog.Get(entry.Key)))
            .ToArray();
    }

    public static IReadOnlyList<PublicProgramRecommendation> GetRecommendations(
        IReadOnlyList<ProgramScore> recommendations)
    {
        return recommendations
            .Select(recommendation =>
            {
                var code = ProgramDisplayCatalog.Normalize(recommendation.Program);
                return new PublicProgramRecommendation(
                    code,
                    ProgramDisplayCatalog.GetName(code),
                    recommendation.Score,
                    ProgramInformationCatalog.Get(code),
                    SchoolOfferingCatalog.Get(code));
            })
            .ToArray();
    }

    public static string ToSlug(string value) =>
        Regex.Replace(value.Trim().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
}
