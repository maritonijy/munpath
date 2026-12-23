using MunPath.DTOs.Recommendation;
using MunPath.Models.Recommendation;

namespace MunPath.Services.Assessment;

/// <summary>One rating-scale item. Interests map to a RIASEC area; personality items do not.</summary>
public sealed record RatingItem(string Field, string Label, string RiasecArea, string Statement, string Icon);

/// <summary>
/// Assembles the 32-item assessment form: sixteen interest and personality
/// statements first, then sixteen reasoning problems written in the four ICAR item
/// types. The strand is a profile field and is not counted among the 32. The rating
/// fields keep the same names, wording and 1-5 scoring the trained model already
/// uses, so its interest and personality inputs are unchanged.
/// </summary>
public static class AssessmentJourneyBuilder
{
    public const string AgreementHelp =
        "Choose how much you agree with the statement. There is no right answer.";

    public static readonly IReadOnlyList<RatingItem> InterestItems =
    [
        new("IntHandsOn", "Hands-on work", "Realistic",
            "I enjoy building, repairing, or putting physical things together.", "bi-tools"),
        new("IntTech", "Technology", "Realistic",
            "I like learning how new technology, tools, or machines work.", "bi-cpu"),
        new("IntResearch", "Research and investigation", "Investigative",
            "I like asking questions and looking for evidence before I decide something.", "bi-search"),
        new("IntMind", "Understanding people", "Investigative",
            "I am curious about why people think, feel, and behave the way they do.", "bi-lightbulb"),
        new("IntCreative", "Creative work", "Artistic",
            "I enjoy creating original ideas, designs, stories, or media.", "bi-palette"),
        new("IntHelping", "Helping people", "Social",
            "I feel satisfied when I help someone work through a problem.", "bi-heart"),
        new("IntCivic", "Community and civic issues", "Social",
            "I care about issues in my community and want to help improve them.", "bi-people"),
        new("IntBusiness", "Business and money", "Enterprising",
            "I am interested in business, selling, budgeting, or managing money.", "bi-graph-up-arrow"),
        new("IntOrganized", "Organising and planning", "Conventional",
            "I like planning schedules, organising tasks, and keeping things in order.", "bi-list-check"),
        new("IntLaw", "Law and rules", "Conventional",
            "I am interested in laws, rights, and how rules are applied.", "bi-bank")
    ];

    public static readonly IReadOnlyList<RatingItem> SkillItems =
    [
        new("SkillProblemSolving", "Problem solving", "",
            "I can break a difficult problem into smaller steps.", "bi-puzzle"),
        new("SkillCommunication", "Communication", "",
            "I can explain my ideas clearly to other people.", "bi-chat-dots"),
        new("SkillCreativity", "Creativity", "",
            "I can come up with original ideas or solutions.", "bi-stars"),
        new("SkillLeadership", "Leadership", "",
            "I can help a group stay focused on a shared goal.", "bi-flag"),
        new("SkillNumeracy", "Working with numbers", "",
            "I can interpret numbers, graphs, or basic calculations.", "bi-123"),
        new("SkillCaring", "Caring for others", "",
            "I can listen to someone and respond with care.", "bi-person-heart")
    ];

    public static int InterestAndPersonalityQuestionCount => InterestItems.Count + SkillItems.Count;
    public static int ReasoningQuestionCount => AptitudeCatalog.Questions.Count;
    public static int TotalQuestionCount => InterestAndPersonalityQuestionCount + ReasoningQuestionCount;

    /// <summary>
    /// Four choices, no neutral midpoint, so the student commits to a side.
    /// The values stay on the model's original 1-5 scale (1, 2, 4, 5).
    /// </summary>
    private static readonly IReadOnlyList<AssessmentOptionViewModel> AgreementOptions =
    [
        new("1", "Strongly disagree"),
        new("2", "Disagree"),
        new("4", "Agree"),
        new("5", "Strongly agree")
    ];

    /// <summary>
    /// Four choices, no middle "getting there" option, so the self-check has no
    /// neutral answer either. The values stay on the model's original 1-5 scale
    /// (1, 2, 4, 5).
    /// </summary>
    private static readonly IReadOnlyList<AssessmentOptionViewModel> ConfidenceOptions =
    [
        new("1", "Not yet", "I have not really tried this."),
        new("2", "Starting", "I can do it with a lot of help."),
        new("4", "Confident", "I can do it on my own."),
        new("5", "Very confident", "I can do it and help others.")
    ];

    public static readonly IReadOnlyList<(string Value, string Label, string Description, string Icon)> Strands =
    [
        new("STEM", "STEM",
            "Science, Technology, Engineering and Mathematics — for science, numbers and technical problems.",
            "bi-gear"),
        new("ABM", "ABM",
            "Accountancy, Business and Management — for business, money and organising.",
            "bi-briefcase"),
        new("HUMSS", "HUMSS",
            "Humanities and Social Sciences — for people, ideas, writing and society.",
            "bi-book"),
        new("GAS", "GAS",
            "General Academic Strand — a flexible strand that keeps several areas open.",
            "bi-compass"),
        new("TVL", "TVL",
            "Technical-Vocational-Livelihood — hands-on, practical skills for work and further study.",
            "bi-wrench-adjustable")
    ];

    private static readonly string[] OptionLetters = ["A", "B", "C", "D", "E"];

    /// <summary>
    /// Builds the form. Pass <paramref name="restoreAnswers"/> when re-rendering after a
    /// validation error so the student's interest and personality choices stay selected.
    /// </summary>
    public static AssessmentFormViewModel Build(
        RecommendationRequestDto answers,
        string draftKey,
        bool restoreAnswers = false)
    {
        var sections = new List<AssessmentSectionViewModel>
        {
            BuildAboutYouSection(),
            BuildInterestSection(answers, restoreAnswers),
            BuildReasoningSection()
        };

        return new AssessmentFormViewModel(sections, draftKey);
    }

    private static AssessmentSectionViewModel BuildAboutYouSection() => new(
        "about-you", "Section 1", "About you",
        "Start with the strand you are taking now. Your strand is one of the inputs MunPath uses when it compares you with college programs.",
        "bi-person-badge", "#1B2F7A",
        [
            new AssessmentStepViewModel(
                "strand", "strand", "Your senior high school strand",
                "Which strand are you taking?",
                "Choose the strand you are enrolled in. If it is not listed, you can skip this question.",
                Strands.Select(strand => new AssessmentOptionViewModel(
                    strand.Value, strand.Label, strand.Description, strand.Icon)).ToArray(),
                "SHSStrandChoice", null)
        ]);

    /// <summary>
    /// The first sixteen questions: ten RIASEC interest statements, then six short
    /// personality self-checks. Both halves are answered on the same agreement scale.
    /// </summary>
    private static AssessmentSectionViewModel BuildInterestSection(
        RecommendationRequestDto answers,
        bool restoreAnswers) => new(
        "interests", "Section 2", "Interests and personality",
        "Sixteen statements, one at a time. The first ten cover the six RIASEC interest areas: Realistic, Investigative, Artistic, Social, Enterprising and Conventional. The last six are short self-checks about how you work with problems, people and plans.",
        "bi-stars", "#9E1B25",
        InterestItems.Select(item => new AssessmentStepViewModel(
            item.Field, "interest", $"Interest · {item.RiasecArea}",
            item.Statement, AgreementHelp, AgreementOptions, item.Field,
            restoreAnswers ? ValueOf(answers, item.Field) : null))
        .Concat(SkillItems.Select(item => new AssessmentStepViewModel(
            item.Field, "interest", "Personality · self-check",
            item.Statement,
            "Choose the level that feels closest to you right now. Most people are still practising at least one of these.",
            ConfidenceOptions, item.Field,
            restoreAnswers ? ValueOf(answers, item.Field) : null)))
        .ToArray(),
        "Interest and personality answers describe what you enjoy and how you work right now. They are not a score of how good you are at anything.");

    private static AssessmentSectionViewModel BuildReasoningSection() => new(
        "thinking", "Section 3", "How you think",
        "Sixteen problems across four reasoning areas, written in the item types used by the International Cognitive Ability Resource (ICAR): matrix reasoning, number and letter series, verbal reasoning, and 3D rotation. Each problem has one correct answer.",
        "bi-diagram-3", "#0F766E",
        AptitudeCatalog.Domains.SelectMany(domain => AptitudeCatalog.ForDomain(domain.Key)
            .Select(question => new AssessmentStepViewModel(
                AptitudeCatalog.FieldName(question.Id),
                "aptitude",
                domain.Name,
                question.Prompt,
                question.Instructions,
                question.Options.Select((option, index) => new AssessmentOptionViewModel(
                    index.ToString(), option, null, OptionLetters[index])).ToArray(),
                AptitudeCatalog.FieldName(question.Id),
                null,
                IsCompact: true))).ToArray(),
        AptitudeCatalog.Disclaimer);

    /// <summary>Reads a rating property by the field name used by the form.</summary>
    public static int RatingOf(RecommendationRequestDto answers, string field) =>
        field switch
        {
            "IntHandsOn" => answers.IntHandsOn,
            "IntResearch" => answers.IntResearch,
            "IntCreative" => answers.IntCreative,
            "IntHelping" => answers.IntHelping,
            "IntBusiness" => answers.IntBusiness,
            "IntOrganized" => answers.IntOrganized,
            "IntLaw" => answers.IntLaw,
            "IntCivic" => answers.IntCivic,
            "IntTech" => answers.IntTech,
            "IntMind" => answers.IntMind,
            "SkillProblemSolving" => answers.SkillProblemSolving,
            "SkillCommunication" => answers.SkillCommunication,
            "SkillCreativity" => answers.SkillCreativity,
            "SkillLeadership" => answers.SkillLeadership,
            "SkillNumeracy" => answers.SkillNumeracy,
            "SkillCaring" => answers.SkillCaring,
            _ => 0
        };

    private static string? ValueOf(RecommendationRequestDto answers, string field)
    {
        var rating = RatingOf(answers, field);
        return rating is >= 1 and <= 5 ? rating.ToString() : null;
    }
}
