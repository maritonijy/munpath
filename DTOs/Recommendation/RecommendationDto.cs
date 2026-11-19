using System.ComponentModel.DataAnnotations;
using MunPath.Services.Recommendation;

namespace MunPath.DTOs.Recommendation;

/// <summary>
/// What the questionnaire form posts. Property names must match the form field names in Index.cshtml.
/// </summary>
public class RecommendationRequestDto
{
    // Subject scores: number of correct answers (0-2)
    [Range(0, 2)] public int ScoreMath { get; set; } = 1;
    [Range(0, 2)] public int ScoreScience { get; set; } = 1;
    [Range(0, 2)] public int ScoreEnglish { get; set; } = 1;
    [Range(0, 2)] public int ScoreFilipino { get; set; } = 1;
    [Range(0, 2)] public int ScoreSocialSci { get; set; } = 1;
    [Range(0, 2)] public int ScoreHardware { get; set; } = 1;
    [Range(0, 2)] public int ScoreSoftware { get; set; } = 1;
    [Range(0, 2)] public int ScoreAccounting { get; set; } = 1;

    // Interests: rating 1-5
    [Range(1, 5)] public int IntHandsOn { get; set; } = 3;
    [Range(1, 5)] public int IntResearch { get; set; } = 3;
    [Range(1, 5)] public int IntCreative { get; set; } = 3;
    [Range(1, 5)] public int IntHelping { get; set; } = 3;
    [Range(1, 5)] public int IntBusiness { get; set; } = 3;
    [Range(1, 5)] public int IntOrganized { get; set; } = 3;
    [Range(1, 5)] public int IntLaw { get; set; } = 3;
    [Range(1, 5)] public int IntCivic { get; set; } = 3;
    [Range(1, 5)] public int IntTech { get; set; } = 3;
    [Range(1, 5)] public int IntMind { get; set; } = 3;

    // Skills: rating 1-5
    [Range(1, 5)] public int SkillProblemSolving { get; set; } = 3;
    [Range(1, 5)] public int SkillCommunication { get; set; } = 3;
    [Range(1, 5)] public int SkillCreativity { get; set; } = 3;
    [Range(1, 5)] public int SkillLeadership { get; set; } = 3;
    [Range(1, 5)] public int SkillNumeracy { get; set; } = 3;
    [Range(1, 5)] public int SkillCaring { get; set; } = 3;

    [Required, RegularExpression("^(ABM|GAS|HUMSS|STEM|TVL|UNSPECIFIED)$")]
    public string SHSStrand { get; set; } = "UNSPECIFIED";

    /// <summary>Copies the answers into the ML.NET input. Program (the label) stays empty.</summary>
    public StudentInput ToStudentInput() => new()
    {
        ScoreMath = ScoreMath,
        ScoreScience = ScoreScience,
        ScoreEnglish = ScoreEnglish,
        ScoreFilipino = ScoreFilipino,
        ScoreSocialSci = ScoreSocialSci,
        ScoreHardware = ScoreHardware,
        ScoreSoftware = ScoreSoftware,
        ScoreAccounting = ScoreAccounting,

        IntHandsOn = IntHandsOn,
        IntResearch = IntResearch,
        IntCreative = IntCreative,
        IntHelping = IntHelping,
        IntBusiness = IntBusiness,
        IntOrganized = IntOrganized,
        IntLaw = IntLaw,
        IntCivic = IntCivic,
        IntTech = IntTech,
        IntMind = IntMind,

        SkillProblemSolving = SkillProblemSolving,
        SkillCommunication = SkillCommunication,
        SkillCreativity = SkillCreativity,
        SkillLeadership = SkillLeadership,
        SkillNumeracy = SkillNumeracy,
        SkillCaring = SkillCaring,

        SHSStrand = SHSStrand,
        Program = ""
    };

    public IReadOnlyDictionary<string, int> ToInterestProfile() => new Dictionary<string, int>
    {
        ["Realistic"] = ToPercent((IntHandsOn + IntTech) / 2.0),
        ["Investigative"] = ToPercent((IntResearch + IntMind) / 2.0),
        ["Artistic"] = ToPercent(IntCreative),
        ["Social"] = ToPercent((IntHelping + IntCivic) / 2.0),
        ["Enterprising"] = ToPercent(IntBusiness),
        ["Conventional"] = ToPercent((IntOrganized + IntLaw) / 2.0)
    };

    private static int ToPercent(double rating) => (int)Math.Round((rating - 1) * 25);
}
