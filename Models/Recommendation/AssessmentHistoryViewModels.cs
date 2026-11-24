namespace MunPath.Models.Recommendation;

public sealed record AssessmentHistoryItemViewModel(
    int Id, string AssessmentType, DateTime CompletedAtUtc,
    IReadOnlyDictionary<string, int> InterestProfile,
    IReadOnlyList<MunPath.Services.Recommendation.ProgramScore> Recommendations);

public sealed record AssessmentHistoryPageViewModel(
    IReadOnlyList<AssessmentHistoryItemViewModel> Assessments,
    int TotalAssessments, DateTime? LatestAssessmentUtc, int SavedRecommendations,
    IReadOnlyList<AssessmentHistoryItemViewModel> AllAssessments);

public sealed record AssessmentHistoryResultViewModel(
    AssessmentHistoryItemViewModel Assessment,
    IReadOnlyList<MunPath.Services.Assessment.AssessmentResponse> AssessmentScores);

public sealed record AssessmentComparisonViewModel(
    AssessmentHistoryItemViewModel Earlier,
    AssessmentHistoryItemViewModel Later,
    IReadOnlyList<(string Name, int Earlier, int Later)> InterestChanges);
