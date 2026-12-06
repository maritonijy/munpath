using MunPath.DTOs.Recommendation;
using MunPath.Models.Recommendation;
using MunPath.Services.Recommendation;

namespace MunPath.Services.Assessment;

/// <summary>
/// Turns the three separate parts of the assessment into the results dashboard.
/// The parts are kept apart on purpose: reasoning performance comes from scored
/// problems, while interests and personality are self-reported. The model receives
/// the interests, personality ratings and the reasoning-derived academic inputs.
/// </summary>
public static class AssessmentInsights
{
    private static readonly IReadOnlyDictionary<string, string> InterestDescriptions =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Realistic"] = "Hands-on work with tools, machines, materials or technology.",
            ["Investigative"] = "Research, analysis, and working out how things work.",
            ["Artistic"] = "Creative expression through ideas, design, writing or media.",
            ["Social"] = "Helping, teaching, and understanding people.",
            ["Enterprising"] = "Leading, persuading, and building something new.",
            ["Conventional"] = "Organising information, following procedures, keeping things accurate."
        };

    /// <summary>
    /// Descriptive links between a program and RIASEC areas, used only to explain a
    /// recommendation in words. These are not model weights and do not change any score.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string[]> RelatedAreas =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["BSA"] = ["Conventional", "Enterprising"],
            ["ACT"] = ["Realistic", "Conventional"],
            ["BEED"] = ["Social", "Conventional"],
            ["BSBA"] = ["Enterprising", "Conventional"],
            ["BSED"] = ["Social", "Investigative"],
            ["COMM"] = ["Artistic", "Social"],
            ["CRIM"] = ["Realistic", "Social"],
            ["CS"] = ["Investigative", "Realistic"],
            ["IT"] = ["Realistic", "Investigative"],
            ["POLSCI"] = ["Enterprising", "Investigative"],
            ["PSYCH"] = ["Investigative", "Social"],
            ["ARCH"] = ["Artistic", "Realistic"],
            ["CE"] = ["Realistic", "Investigative"],
            ["CPE"] = ["Realistic", "Investigative"],
            ["EE"] = ["Realistic", "Investigative"],
            ["ECE"] = ["Realistic", "Investigative"],
            ["ENVE"] = ["Realistic", "Investigative"],
            ["IE"] = ["Conventional", "Investigative"],
            ["ME"] = ["Realistic", "Investigative"],
            ["PAD"] = ["Enterprising", "Conventional"],
            ["BSMA"] = ["Conventional", "Enterprising"],
            ["BSISM"] = ["Realistic", "Conventional"],
            ["BSW"] = ["Social", "Investigative"],
            ["BSAIS"] = ["Conventional", "Investigative"],
            ["BSENT"] = ["Enterprising", "Social"],
            ["BSLM"] = ["Conventional", "Enterprising"],
            ["BAIS"] = ["Enterprising", "Investigative"],
            ["BSTM"] = ["Enterprising", "Social"],
            ["BSHM"] = ["Enterprising", "Social"],
            ["BSCA"] = ["Conventional", "Enterprising"],
            ["BSREM"] = ["Enterprising", "Conventional"],
            ["BTVTED"] = ["Social", "Realistic"],
            ["BSOA"] = ["Conventional", "Social"],
            ["BECED"] = ["Social"],
            ["BSNED"] = ["Social", "Investigative"]
        };

    public static AssessmentResultsViewModel Build(
        RecommendationRequestDto answers,
        IReadOnlyList<ProgramScore> recommendations,
        IReadOnlyDictionary<string, int> aptitudeCorrect,
        IReadOnlyDictionary<string, int> aptitudeTotals,
        IReadOnlyDictionary<string, string> aptitudeAnswers,
        string draftKey)
    {
        var interests = BuildInterests(answers);
        var skills = BuildSkills(answers);
        var aptitude = BuildAptitude(aptitudeCorrect, aptitudeTotals, aptitudeAnswers);
        var reasoning = BuildReasoning(aptitude.Domains);

        var strand = AssessmentJourneyBuilder.Strands
            .FirstOrDefault(item => item.Value.Equals(answers.SHSStrand, StringComparison.OrdinalIgnoreCase));
        var strandLabel = "No strand recorded";
        if (!string.IsNullOrWhiteSpace(strand.Label))
        {
            strandLabel = $"{strand.Label} — {strand.Description.Split('—')[0].Trim()}";
        }

        var topInterest = interests[0].Name;
        var programs = recommendations
            .Select(recommendation => BuildProgramExplanation(recommendation, interests, reasoning, strand.Label ?? ""))
            .ToArray();

        return new AssessmentResultsViewModel(
            programs,
            interests,
            reasoning,
            skills,
            aptitude,
            strandLabel,
            topInterest,
            BuildSuggestions(interests, reasoning, skills, aptitude),
            draftKey);
    }

    private static IReadOnlyList<InterestAreaResult> BuildInterests(RecommendationRequestDto answers)
    {
        // Percentages come from the existing ToInterestProfile calculation so the
        // RIASEC profile keeps meaning exactly what it did before.
        var profile = answers.ToInterestProfile();
        var ordered = profile
            .OrderByDescending(entry => entry.Value)
            .ThenBy(entry => entry.Key, StringComparer.Ordinal)
            .ToArray();

        // Every area at least as strong as the runner-up is marked, so ties read consistently.
        var cutOff = ordered.Length > 1 ? ordered[1].Value : ordered[0].Value;
        var strengths = ordered
            .Where(entry => entry.Value >= cutOff)
            .Select(entry => entry.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return ordered.Select(entry => new InterestAreaResult(
            entry.Key,
            entry.Value,
            InterestDescriptions.GetValueOrDefault(entry.Key, ""),
            strengths.Contains(entry.Key))).ToArray();
    }

    /// <summary>The four reasoning areas shown as the profile behind the model's academic inputs.</summary>
    private static IReadOnlyList<SubjectResult> BuildReasoning(
        IReadOnlyList<AptitudeDomainResult> domains) =>
        domains
            .Select(domain => new SubjectResult(domain.Name, domain.Correct, domain.Total))
            .ToArray();

    private static IReadOnlyList<SkillResult> BuildSkills(RecommendationRequestDto answers) =>
        AssessmentJourneyBuilder.SkillItems
            .Select(item => new SkillResult(item.Label, AssessmentJourneyBuilder.RatingOf(answers, item.Field)))
            .ToArray();

    private static AptitudeProfileViewModel BuildAptitude(
        IReadOnlyDictionary<string, int> correct,
        IReadOnlyDictionary<string, int> totals,
        IReadOnlyDictionary<string, string> answers)
    {
        var domains = AptitudeCatalog.Domains
            .Select(domain => new AptitudeDomainResult(
                domain.Name,
                domain.Icon,
                correct.GetValueOrDefault(domain.Key),
                totals.GetValueOrDefault(domain.Key)))
            .ToArray();

        var ordered = domains.OrderByDescending(domain => domain.Percent).ThenBy(domain => domain.Name).ToArray();
        var totalCorrect = domains.Sum(domain => domain.Correct);
        var totalItems = domains.Sum(domain => domain.Total);

        var review = AptitudeCatalog.Questions.Select(question =>
        {
            var domain = AptitudeCatalog.Domains.First(item => item.Key == question.DomainKey);
            var chosen = -1;
            if (answers.TryGetValue(AptitudeCatalog.FieldName(question.Id), out var posted))
            {
                int.TryParse(posted, out chosen);
            }

            var inRange = chosen >= 0 && chosen < question.Options.Count;
            return new AptitudeReviewItem(
                domain.Name,
                question.Prompt,
                inRange ? question.Options[chosen] : "No answer",
                question.Options[question.CorrectOption],
                question.Explanation,
                inRange && chosen == question.CorrectOption);
        }).ToArray();

        return new AptitudeProfileViewModel(
            domains,
            totalCorrect,
            totalItems,
            ordered.Length > 0 ? ordered[0].Name : "—",
            ordered.Length > 0 ? ordered[^1].Name : "—",
            review);
    }

    private static ProgramExplanation BuildProgramExplanation(
        ProgramScore recommendation,
        IReadOnlyList<InterestAreaResult> interests,
        IReadOnlyList<SubjectResult> reasoning,
        string strand)
    {
        var information = ProgramInformationCatalog.Get(recommendation.Program);
        var areas = RelatedAreas.GetValueOrDefault(ProgramDisplayCatalog.Normalize(recommendation.Program), []);
        var reasons = new List<string>();

        var matching = interests
            .Where(interest => areas.Contains(interest.Name, StringComparer.OrdinalIgnoreCase))
            .ToArray();
        if (matching.Length > 0)
        {
            reasons.Add(
                $"Related interest areas: {string.Join(" and ", areas)}. Your " +
                $"{matching[0].Name} score was {matching[0].Percent}%.");
        }
        else
        {
            reasons.Add($"This program is usually linked with {string.Join(" and ", areas)} interests.");
        }

        var strongestArea = reasoning.OrderByDescending(area => area.Score).ThenBy(area => area.Label).First();
        reasons.Add(strongestArea.Score > 0
            ? $"Your strongest reasoning area in this assessment was {strongestArea.Label} " +
              $"({strongestArea.Score} of {strongestArea.Max} correct)."
            : "No reasoning area stood out in your answers this time, so the match leaned on your " +
              "interests, personality and strand.");

        if (!string.IsNullOrWhiteSpace(strand) && !strand.Equals("UNSPECIFIED", StringComparison.OrdinalIgnoreCase))
        {
            reasons.Add($"Your {strand} strand was one of the inputs MunPath compared with this program.");
        }

        return new ProgramExplanation(
            recommendation.Program,
            ProgramDisplayCatalog.GetName(recommendation.Program),
            recommendation.Score,
            information.MainFocus,
            reasons);
    }

    private static IReadOnlyList<string> BuildSuggestions(
        IReadOnlyList<InterestAreaResult> interests,
        IReadOnlyList<SubjectResult> reasoning,
        IReadOnlyList<SkillResult> skills,
        AptitudeProfileViewModel aptitude)
    {
        var suggestions = new List<string>();

        var lowestInterest = interests[^1];
        suggestions.Add(
            $"Your lowest interest area was {lowestInterest.Name} ({lowestInterest.Percent}%). " +
            "That does not close any door. It only means fewer of your answers pointed that way.");

        var weakestArea = reasoning.OrderBy(area => area.Score).ThenBy(area => area.Label).First();
        suggestions.Add(weakestArea.Score >= weakestArea.Max
            ? "You answered every reasoning problem correctly this time, so there was no area gap to point out."
            : $"You answered {weakestArea.Score} of {weakestArea.Max} {weakestArea.Label} problems correctly. " +
              "Practising that kind of problem a little at a time can widen the programs you feel ready for.");

        var lowestSkill = skills.OrderBy(skill => skill.Rating).ThenBy(skill => skill.Label).First();
        suggestions.Add(
            $"You rated {lowestSkill.Label} lowest ({lowestSkill.Rating} of 5). " +
            "Pick one small, repeatable way to practise it this month.");

        suggestions.Add(
            $"In the reasoning section, {aptitude.NeedsPractice} had the fewest correct answers, and you answered " +
            $"{aptitude.Correct} of {aptitude.Total} problems correctly overall. These items have not been validated " +
            "on Filipino senior high school students, so treat the pattern as something to explore with your " +
            "counselor rather than a verdict.");

        return suggestions;
    }
}
