using MunPath.Services.Recommendation;

namespace MunPath.Models.Recommendation;

/// <summary>One selectable answer in a sectioned assessment step.</summary>
public sealed record AssessmentOptionViewModel(
    string Value,
    string Label,
    string? Description = null,
    string? Icon = null);

/// <summary>
/// A single question in the journey. One shape covers every format: strand cards,
/// subject items, agreement scales, aptitude problems and scenarios. The format is
/// carried by <paramref name="Kind"/> so the view can style it appropriately.
/// </summary>
public sealed record AssessmentStepViewModel(
    string Id,
    string Kind,
    string Badge,
    string Prompt,
    string? Help,
    IReadOnlyList<AssessmentOptionViewModel> Options,
    string FieldName,
    string? SelectedValue,
    bool IsCompact = false);

public sealed record AssessmentSectionViewModel(
    string Key,
    string Eyebrow,
    string Title,
    string Intro,
    string Icon,
    string Accent,
    IReadOnlyList<AssessmentStepViewModel> Steps,
    string? Note = null);

public sealed record AssessmentFormViewModel(
    IReadOnlyList<AssessmentSectionViewModel> Sections,
    string DraftKey)
{
    public int TotalQuestions => Sections.Sum(section => section.Steps.Count);
    public int SectionCount => Sections.Count;
}

// ------------------------------------------------------------------ Results

public sealed record InterestAreaResult(string Name, int Percent, string Description, bool IsStrength);

public sealed record SubjectResult(string Label, int Score, int Max)
{
    public int Percent => Max <= 0 ? 0 : (int)Math.Round(Score * 100.0 / Max);
}

public sealed record SkillResult(string Label, int Rating);

public sealed record AptitudeDomainResult(string Name, string Icon, int Correct, int Total)
{
    public int Percent => Total <= 0 ? 0 : (int)Math.Round(Correct * 100.0 / Total);
}

public sealed record AptitudeReviewItem(
    string Domain,
    string Prompt,
    string Given,
    string Correct,
    string Explanation,
    bool IsCorrect);

public sealed record AptitudeProfileViewModel(
    IReadOnlyList<AptitudeDomainResult> Domains,
    int Correct,
    int Total,
    string Strongest,
    string NeedsPractice,
    IReadOnlyList<AptitudeReviewItem> Review);

public sealed record SituationalApproachResult(string Approach, int Count, string Description);

public sealed record SituationalSummaryViewModel(
    IReadOnlyList<SituationalApproachResult> Approaches,
    int Answered);

public sealed record ProgramExplanation(
    string Program,
    string Name,
    float Score,
    string Focus,
    IReadOnlyList<string> Reasons);

public sealed record AssessmentResultsViewModel(
    IReadOnlyList<ProgramExplanation> Programs,
    IReadOnlyList<InterestAreaResult> Interests,
    IReadOnlyList<SubjectResult> Subjects,
    IReadOnlyList<SkillResult> Skills,
    AptitudeProfileViewModel Aptitude,
    SituationalSummaryViewModel Situational,
    string StrandLabel,
    string StrongestInterest,
    IReadOnlyList<string> DevelopmentSuggestions,
    string DraftKey);
