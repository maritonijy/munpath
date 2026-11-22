using MunPath.Services.Roadmaps;

namespace MunPath.Models.Recommendation;

public sealed record RoadmapProgramCard(
    ProgramRoadmap Roadmap,
    int MatchPercent,
    int CompletedLessonCount);

public sealed record JourneyReminderViewModel(
    string Title,
    string Detail,
    string ActionText,
    string ActionUrl);

public sealed record RoadmapLessonProgress(
    RoadmapLesson Lesson,
    int Number,
    bool IsUnlocked,
    bool IsCompleted);

public sealed record RoadmapsPageViewModel(
    IReadOnlyList<RoadmapProgramCard> Programs);

public sealed record StudyPageViewModel(
    IReadOnlyList<RoadmapProgramCard> Programs,
    ProgramRoadmap? SelectedProgram,
    IReadOnlyList<RoadmapLessonProgress> Lessons,
    bool AllLessonsComplete,
    bool JustCompletedRoadmap);

public sealed record RoadmapLessonPageViewModel(
    ProgramRoadmap Program,
    RoadmapLesson Lesson,
    int LessonNumber,
    int LessonCount,
    bool IsCompleted,
    bool QuizSubmitted,
    int? QuizScore,
    IReadOnlyList<int> SelectedAnswers);
