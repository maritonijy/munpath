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
                        .SelectMany(programGroup =>
                        {
                            if (string.Equals(programGroup.Key, ProgramDisplayCatalog.Engineering, StringComparison.OrdinalIgnoreCase))
                            {
                                return SchoolOfferingCatalog.GetEngineeringDegrees()
                                    .Where(degree => degree.Institutions.Any(institution =>
                                        string.Equals(institution.School, group.Key, StringComparison.OrdinalIgnoreCase)))
                                    .Select(degree => new PublicCollegeProgram(
                                        ProgramDisplayCatalog.Engineering,
                                        $"{degree.Name} ({degree.ShortName})",
                                        null));
                            }

                            var programName = ProgramDisplayCatalog.GetName(programGroup.Key);
                            var detail = programGroup.Select(entry => entry.School.Detail)
                                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)
                                    && !string.Equals(value, programName, StringComparison.OrdinalIgnoreCase));

                            return new[]
                            {
                                new PublicCollegeProgram(
                                    ProgramDisplayCatalog.Normalize(programGroup.Key),
                                    programName,
                                    CleanDetail(detail, programName))
                            };
                        })
                        .OrderBy(program => program.Name, StringComparer.OrdinalIgnoreCase)
                        .ToArray());
            })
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

    private static string? CleanDetail(string? detail, string programName)
    {
        if (string.IsNullOrWhiteSpace(detail))
            return null;

        var value = Regex.Replace(detail.Trim(), @"\s+", " ");
        var majorMatch = Regex.Match(
            value,
            @"(?:,?\s*)majors?\s*(?:in|:)\s*(.+)$",
            RegexOptions.IgnoreCase);

        if (majorMatch.Success)
            return $"Major in {majorMatch.Groups[1].Value.Trim().TrimEnd('.')}.";

        var title = programName.Split('(', 2)[0].Trim();
        if (string.Equals(value, programName, StringComparison.OrdinalIgnoreCase)
            || (title.Length > 4 && value.Contains(title, StringComparison.OrdinalIgnoreCase)))
            return null;

        return value;
    }
}
