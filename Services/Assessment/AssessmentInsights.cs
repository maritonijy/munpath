using MunPath.DTOs.Recommendation;
using MunPath.Models.Recommendation;
using MunPath.Services.Recommendation;

namespace MunPath.Services.Assessment;

/// <summary>
/// Turns the four separate parts of the assessment into the results dashboard.
/// The parts are kept apart on purpose: aptitude performance is a test result,
/// interests and skills are self-reported, and academic scores come from subject
/// items. Nothing here is fed back into the recommendation model.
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

    private static readonly IReadOnlyDictionary<string, string> ApproachDescriptions =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Analytical"] = "You tend to look at the details and work out what is really going on.",
            ["Collaborative"] = "You tend to bring people together and decide as a group.",
            ["Decisive"] = "You tend to act quickly and own the next step.",
            ["Supportive"] = "You tend to check on the people involved first."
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
        IReadOnlyDictionary<string, string> situationalApproaches,
        string draftKey)
    {
        var interests = BuildInterests(answers);
        var subjects = BuildSubjects(answers);
        var skills = BuildSkills(answers);
        var aptitude = BuildAptitude(aptitudeCorrect, aptitudeTotals, aptitudeAnswers);
        var situational = BuildSituational(situationalApproaches);

        var strand = AssessmentJourneyBuilder.Strands
            .FirstOrDefault(item => item.Value.Equals(answers.SHSStrand, StringComparison.OrdinalIgnoreCase));
        var strandLabel = "No strand recorded";
        if (!string.IsNullOrWhiteSpace(strand.Label))
        {
            strandLabel = $"{strand.Label} — {strand.Description.Split('—')[0].Trim()}";
        }

        var topInterest = interests[0].Name;
        var programs = recommendations
            .Select(recommendation => BuildProgramExplanation(recommendation, interests, subjects, strand.Label ?? ""))
            .ToArray();

        return new AssessmentResultsViewModel(
            programs,
            interests,
            subjects,
            skills,
            aptitude,
            situational,
            strandLabel,
            topInterest,
            BuildSuggestions(interests, subjects, skills, aptitude),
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

    private static IReadOnlyList<SubjectResult> BuildSubjects(RecommendationRequestDto answers) =>
        new (string Label, int Score)[]
        {
            ("Mathematics", answers.ScoreMath),
            ("Science", answers.ScoreScience),
            ("English", answers.ScoreEnglish),
            ("Filipino", answers.ScoreFilipino),
            ("Social Science", answers.ScoreSocialSci),
            ("Hardware and electronics", answers.ScoreHardware),
            ("Software and programming", answers.ScoreSoftware),
            ("Accounting and business math", answers.ScoreAccounting)
        }
        .Select(item => new SubjectResult(item.Label, item.Score, AcademicQuizCatalog.MaxScorePerSubject))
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

    private static SituationalSummaryViewModel BuildSituational(
        IReadOnlyDictionary<string, string> approaches)
    {
        var counts = SituationalCatalog.Approaches
            .Select(approach => new SituationalApproachResult(
                approach,
                approaches.Values.Count(value => value.Equals(approach, StringComparison.OrdinalIgnoreCase)),
                ApproachDescriptions.GetValueOrDefault(approach, "")))
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Approach, StringComparer.Ordinal)
            .ToArray();

        return new SituationalSummaryViewModel(counts, approaches.Count);
    }

    private static ProgramExplanation BuildProgramExplanation(
        ProgramScore recommendation,
        IReadOnlyList<InterestAreaResult> interests,
        IReadOnlyList<SubjectResult> subjects,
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

        var strongestSubject = subjects.OrderByDescending(subject => subject.Score).ThenBy(subject => subject.Label).First();
        reasons.Add(strongestSubject.Score > 0
            ? $"Your highest subject score in this assessment was {strongestSubject.Label} " +
              $"({strongestSubject.Score} of {strongestSubject.Max} correct)."
            : "No subject area stood out in your subject answers this time, so the match leaned on your " +
              "interests, skills and strand.");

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
        IReadOnlyList<SubjectResult> subjects,
        IReadOnlyList<SkillResult> skills,
        AptitudeProfileViewModel aptitude)
    {
        var suggestions = new List<string>();

        var lowestInterest = interests[^1];
        suggestions.Add(
            $"Your lowest interest area was {lowestInterest.Name} ({lowestInterest.Percent}%). " +
            "That does not close any door. It only means fewer of your answers pointed that way.");

        var weakestSubject = subjects.OrderBy(subject => subject.Score).ThenBy(subject => subject.Label).First();
        suggestions.Add(weakestSubject.Score >= weakestSubject.Max
            ? "You answered every subject item correctly this time, so there was no subject gap to point out."
            : $"You answered {weakestSubject.Score} of {weakestSubject.Max} {weakestSubject.Label} items correctly. " +
              "Reviewing that subject a little at a time can widen the programs you feel ready for.");

        var lowestSkill = skills.OrderBy(skill => skill.Rating).ThenBy(skill => skill.Label).First();
        suggestions.Add(
            $"You rated {lowestSkill.Label} lowest ({lowestSkill.Rating} of 5). " +
            "Pick one small, repeatable way to practise it this month.");

        suggestions.Add(
            $"In the aptitude section, {aptitude.NeedsPractice} had the fewest correct answers, and you answered " +
            $"{aptitude.Correct} of {aptitude.Total} problems correctly overall. These items are still under review, " +
            "so treat the pattern as something to explore with your counselor rather than a verdict.");

        return suggestions;
    }
}
