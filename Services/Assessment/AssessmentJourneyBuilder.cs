using MunPath.DTOs.Recommendation;
using MunPath.Models.Recommendation;

namespace MunPath.Services.Assessment;

/// <summary>One rating-scale item. Interests map to a RIASEC area; skills do not.</summary>
public sealed record RatingItem(string Field, string Label, string RiasecArea, string Statement, string Icon);

/// <summary>
/// Assembles the sectioned assessment form. Question wording is the same underlying
/// instrument used before: the same ten interest fields, six skill fields and sixteen
/// subject items, with the same 1-5 and 0-2 scoring, so the model inputs are unchanged.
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

    private static readonly IReadOnlyList<AssessmentOptionViewModel> AgreementOptions =
    [
        new("1", "Strongly disagree"),
        new("2", "Disagree"),
        new("3", "Neutral"),
        new("4", "Agree"),
        new("5", "Strongly agree")
    ];

    private static readonly IReadOnlyList<AssessmentOptionViewModel> ConfidenceOptions =
    [
        new("1", "Not yet", "I have not really tried this."),
        new("2", "Starting", "I can do it with a lot of help."),
        new("3", "Getting there", "I can do it with some help."),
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
    /// validation error so the student's interest and skill choices stay selected.
    /// </summary>
    public static AssessmentFormViewModel Build(
        RecommendationRequestDto answers,
        string draftKey,
        bool restoreAnswers = false)
    {
        var sections = new List<AssessmentSectionViewModel>
        {
            BuildAboutYouSection(),
            BuildAcademicSection(),
            BuildInterestSection(answers, restoreAnswers),
            BuildAptitudeSection(),
            BuildSkillsSection(answers, restoreAnswers),
            BuildSituationalSection()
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

    private static AssessmentSectionViewModel BuildAcademicSection() => new(
        "academic", "Section 2", "Academic assessment",
        "Sixteen short subject questions, two for each subject. They measure how comfortable you are with the subject matter behind different college programs, not your general intelligence.",
        "bi-journal-bookmark", "#3560C8",
        AcademicQuizCatalog.Questions.Select(question => new AssessmentStepViewModel(
            AcademicQuizCatalog.FieldName(question.Id),
            "academic",
            question.SubjectLabel,
            question.Prompt,
            null,
            question.Options.Select((option, index) => new AssessmentOptionViewModel(
                index.ToString(), option, null, OptionLetters[index])).ToArray(),
            AcademicQuizCatalog.FieldName(question.Id),
            null,
            IsCompact: true)).ToArray(),
        "You will not see which answers were correct. That feedback is reserved for the results page, so one item cannot guide the next.");

    private static AssessmentSectionViewModel BuildInterestSection(
        RecommendationRequestDto answers,
        bool restoreAnswers) => new(
        "interests", "Section 3", "What you enjoy",
        "Ten statements about the kind of work you like. They cover the six RIASEC areas: Realistic, Investigative, Artistic, Social, Enterprising and Conventional.",
        "bi-stars", "#9E1B25",
        InterestItems.Select(item => new AssessmentStepViewModel(
            item.Field, "interest", $"Interest · {item.RiasecArea}",
            item.Statement, AgreementHelp, AgreementOptions, item.Field,
            restoreAnswers ? ValueOf(answers, item.Field) : null)).ToArray(),
        "Interest answers describe what you enjoy. They are not a score of how good you are at anything.");

    private static AssessmentSectionViewModel BuildAptitudeSection() => new(
        "aptitude", "Section 4", "How you think",
        "Twelve problems across six reasoning areas. Each one has a correct answer, and they get a little harder as you go.",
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

    private static AssessmentSectionViewModel BuildSkillsSection(
        RecommendationRequestDto answers,
        bool restoreAnswers) => new(
        "skills", "Section 5", "What you can do",
        "Six quick self-checks. These are about what you can already do today, not what you would like to be good at.",
        "bi-tools", "#C98A0B",
        SkillItems.Select(item => new AssessmentStepViewModel(
            item.Field, "skill", "Skill · self-check",
            item.Statement,
            "Choose the level that feels closest to you right now. Most people are still practising at least one of these.",
            ConfidenceOptions, item.Field,
            restoreAnswers ? ValueOf(answers, item.Field) : null)).ToArray(),
        "Skills here are your own rating. MunPath treats them as self-reported, not as a test result.");

    private static AssessmentSectionViewModel BuildSituationalSection() => new(
        "situations", "Section 6", "How you respond",
        "Three short school situations. There is no best answer — each option is a different, reasonable approach.",
        "bi-signpost-split", "#7C3AED",
        SituationalCatalog.Scenarios.Select(scenario => new AssessmentStepViewModel(
            SituationalCatalog.FieldName(scenario.Id),
            "situational",
            scenario.Title,
            scenario.Setup,
            "Choose the response closest to what you would actually do.",
            scenario.Options.Select((option, index) => new AssessmentOptionViewModel(
                index.ToString(), option.Label, null, OptionLetters[index])).ToArray(),
            SituationalCatalog.FieldName(scenario.Id),
            null)).ToArray(),
        "These answers are not graded. They give you and your counselor a starting point for talking about how you handle school situations.");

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
