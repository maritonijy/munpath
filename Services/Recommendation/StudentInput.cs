using Microsoft.ML.Data;

namespace MunPath.Services.Recommendation;

/// <summary>
/// One student's answers. Column indexes match munpath_synthetic_training.csv.
/// StudentId (0) and IsSynthetic (26) are deliberately not loaded.
/// Program is the label: it is read during training and left empty when predicting.
/// </summary>
public class StudentInput
{
    // Subject scores (0-2)
    [LoadColumn(1)] public float ScoreMath { get; set; }
    [LoadColumn(2)] public float ScoreScience { get; set; }
    [LoadColumn(3)] public float ScoreEnglish { get; set; }
    [LoadColumn(4)] public float ScoreFilipino { get; set; }
    [LoadColumn(5)] public float ScoreSocialSci { get; set; }
    [LoadColumn(6)] public float ScoreHardware { get; set; }
    [LoadColumn(7)] public float ScoreSoftware { get; set; }

    // Interests (2-5)
    [LoadColumn(8)] public float IntHandsOn { get; set; }
    [LoadColumn(9)] public float IntResearch { get; set; }
    [LoadColumn(10)] public float IntCreative { get; set; }
    [LoadColumn(11)] public float IntHelping { get; set; }
    [LoadColumn(12)] public float IntBusiness { get; set; }
    [LoadColumn(13)] public float IntOrganized { get; set; }
    [LoadColumn(14)] public float IntLaw { get; set; }
    [LoadColumn(15)] public float IntCivic { get; set; }
    [LoadColumn(16)] public float IntTech { get; set; }
    [LoadColumn(17)] public float IntMind { get; set; }

    // Skills
    [LoadColumn(18)] public float SkillProblemSolving { get; set; }
    [LoadColumn(19)] public float SkillCommunication { get; set; }
    [LoadColumn(20)] public float SkillCreativity { get; set; }
    [LoadColumn(21)] public float SkillLeadership { get; set; }
    [LoadColumn(22)] public float SkillNumeracy { get; set; }
    [LoadColumn(23)] public float SkillCaring { get; set; }

    // Strand: ABM, GAS, HUMSS, STEM, TVL
    [LoadColumn(24)] public string SHSStrand { get; set; } = "";

    // Correct answers to the BSA-focused accounting questions (0-2).
    [LoadColumn(25)] public float ScoreAccounting { get; set; }

    // Label (training only). Leave empty when predicting.
    [LoadColumn(26)] public string Program { get; set; } = "";
}
