using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Recommendation;
using MunPath.Services.Roadmaps;
using MunPath.Services.Recommendation;

namespace MunPath.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public DashboardController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Forbid();
        }

        var matches = await _dbContext.StudentProgramMatches
            .Where(match => match.UserId == userId)
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.ProgramCode)
            .Select(match => new ProgramScore(match.ProgramCode, match.Score))
            .ToListAsync();

        var profileJson = await _dbContext.studentAcademicRecords
            .Where(record => record.UserId == userId)
            .Select(record => record.InterestProfile)
            .SingleOrDefaultAsync();
        ViewBag.InterestProfile = profileJson == null
            ? null
            : JsonSerializer.Deserialize<Dictionary<string, int>>(profileJson);

        var roadmapData = await LoadTopRoadmapsAsync(userId);
        ViewBag.RoadmapCompletedLessons = roadmapData.Programs.Sum(program => program.CompletedLessonCount);
        ViewBag.RoadmapTotalLessons = roadmapData.Programs.Sum(program => program.Roadmap.Lessons.Count);
        ViewBag.RoadmapExperiencePoints = roadmapData.ExperiencePoints;

        return View(matches);
    }

    [HttpGet]
    public IActionResult Settings()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Roadmaps()
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();
        var data = await LoadTopRoadmapsAsync(userId);
        return View(new RoadmapsPageViewModel(data.Programs));
    }

    [HttpGet]
    public async Task<IActionResult> Study(string? programCode)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();
        var data = await LoadTopRoadmapsAsync(userId);
        var selected = programCode == null
            ? null
            : data.Programs.FirstOrDefault(program => string.Equals(program.Roadmap.Code, programCode, StringComparison.OrdinalIgnoreCase));

        if (programCode != null && selected == null) return NotFound();

        IReadOnlyList<RoadmapLessonProgress> lessons = selected == null
            ? []
            : selected.Roadmap.Lessons.Select((lesson, index) => new RoadmapLessonProgress(
                lesson,
                index + 1,
                index == 0 || data.CompletedLessons.Contains(ProgressKey(selected.Roadmap.Code, selected.Roadmap.Lessons[index - 1].Id)),
                data.CompletedLessons.Contains(ProgressKey(selected.Roadmap.Code, lesson.Id)))).ToArray();

        return View(new StudyPageViewModel(
            data.Programs,
            selected?.Roadmap,
            lessons,
            selected != null && lessons.All(lesson => lesson.IsCompleted),
            TempData["RoadmapCompleted"] is string));
    }

    [HttpGet]
    public async Task<IActionResult> Lesson(string programCode, string lessonId)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();
        var data = await LoadTopRoadmapsAsync(userId);
        var program = data.Programs.FirstOrDefault(entry => string.Equals(entry.Roadmap.Code, programCode, StringComparison.OrdinalIgnoreCase))?.Roadmap;
        if (program == null) return NotFound();

        var lessonIndex = FindLessonIndex(program, lessonId);
        if (lessonIndex < 0) return NotFound();
        if (lessonIndex > 0 && !data.CompletedLessons.Contains(ProgressKey(program.Code, program.Lessons[lessonIndex - 1].Id)))
        {
            return RedirectToAction(nameof(Study), new { programCode = program.Code });
        }

        ViewBag.LessonPassed = TempData["LessonPassed"] as string;
        return View(BuildLessonPage(program, lessonIndex, data.CompletedLessons.Contains(ProgressKey(program.Code, lessonId))));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitLessonQuiz(string programCode, string lessonId, List<int>? answers)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();
        var data = await LoadTopRoadmapsAsync(userId);
        var program = data.Programs.FirstOrDefault(entry => string.Equals(entry.Roadmap.Code, programCode, StringComparison.OrdinalIgnoreCase))?.Roadmap;
        if (program == null) return NotFound();

        var lessonIndex = FindLessonIndex(program, lessonId);
        if (lessonIndex < 0) return NotFound();
        if (lessonIndex > 0 && !data.CompletedLessons.Contains(ProgressKey(program.Code, program.Lessons[lessonIndex - 1].Id)))
        {
            return RedirectToAction(nameof(Study), new { programCode = program.Code });
        }

        var lesson = program.Lessons[lessonIndex];
        answers ??= [];
        var score = answers
            .Select((answer, index) => index < lesson.Quiz.Count && answer == lesson.Quiz[index].CorrectOption)
            .Count(correct => correct);
        var perfect = answers.Count == lesson.Quiz.Count && score == lesson.Quiz.Count;

        if (!perfect)
        {
            var page = BuildLessonPage(program, lessonIndex, data.CompletedLessons.Contains(ProgressKey(program.Code, lesson.Id))) with
            {
                QuizSubmitted = true,
                QuizScore = score,
                SelectedAnswers = answers
            };
            return View("Lesson", page);
        }

        var progressExists = await _dbContext.StudentRoadmapProgress
            .AnyAsync(progress => progress.UserId == userId && progress.ProgramCode == program.Code && progress.LessonId == lesson.Id);
        if (!progressExists)
        {
            _dbContext.StudentRoadmapProgress.Add(new StudentRoadmapProgressModel
            {
                UserId = userId,
                ProgramCode = program.Code,
                LessonId = lesson.Id,
                CompletedAtUtc = DateTimeOffset.UtcNow,
                ExperiencePoints = ExperiencePerLesson
            });
            await _dbContext.SaveChangesAsync();
        }

        if (lessonIndex + 1 < program.Lessons.Count)
        {
            TempData["LessonPassed"] = progressExists
                ? "Perfect score! You already earned XP for this lesson. The next lesson is unlocked."
                : $"Perfect score! You earned +{ExperiencePerLesson} XP, and the next lesson is now unlocked.";
            return RedirectToAction(nameof(Lesson), new
            {
                programCode = program.Code,
                lessonId = program.Lessons[lessonIndex + 1].Id
            });
        }

        TempData["RoadmapCompleted"] = progressExists
            ? "Roadmap complete! You passed every lesson quiz for this program."
            : $"Roadmap complete! You earned +{ExperiencePerLesson} XP and passed every lesson quiz for this program.";
        return RedirectToAction(nameof(Study), new { programCode = program.Code });
    }

    [HttpGet]
    public IActionResult ConfirmDeleteProfile()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProfile(bool confirmDeletion)
    {
        if (!confirmDeletion)
        {
            ViewBag.ConfirmationError = "Please confirm that you want to permanently delete your profile.";
            return View("ConfirmDeleteProfile");
        }

        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Forbid();
        }

        var deletedCount = await _dbContext.Users
            .Where(user => user.Id == userId)
            .ExecuteDeleteAsync();

        if (deletedCount == 0)
        {
            return NotFound();
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private bool TryGetCurrentUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private const int ExperiencePerLesson = 50;

    private async Task<(List<RoadmapProgramCard> Programs, HashSet<string> CompletedLessons, int ExperiencePoints)> LoadTopRoadmapsAsync(int userId)
    {
        var matches = await _dbContext.StudentProgramMatches
            .Where(match => match.UserId == userId)
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.ProgramCode)
            .Take(3)
            .Select(match => new { match.ProgramCode, match.Score })
            .ToListAsync();

        var programCodes = matches.Select(match => match.ProgramCode).ToArray();
        var progress = await _dbContext.StudentRoadmapProgress
            .Where(item => item.UserId == userId && programCodes.Contains(item.ProgramCode))
            .Select(item => new { item.ProgramCode, item.LessonId, item.ExperiencePoints })
            .ToListAsync();
        var completedLessons = progress
            .Select(item => ProgressKey(item.ProgramCode, item.LessonId))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var programs = matches
            .Select(match => ProgramRoadmapCatalog.Get(match.ProgramCode))
            .Where(roadmap => roadmap != null)
            .Select(roadmap => new RoadmapProgramCard(
                roadmap!,
                (int)Math.Round(matches.First(match => string.Equals(match.ProgramCode, roadmap!.Code, StringComparison.OrdinalIgnoreCase)).Score * 100),
                roadmap!.Lessons.Count(lesson => completedLessons.Contains(ProgressKey(roadmap.Code, lesson.Id)))))
            .ToList();

        return (programs, completedLessons, progress.Sum(item => item.ExperiencePoints));
    }

    private static int FindLessonIndex(ProgramRoadmap program, string lessonId) =>
        program.Lessons.ToList().FindIndex(lesson => string.Equals(lesson.Id, lessonId, StringComparison.OrdinalIgnoreCase));

    private static string ProgressKey(string programCode, string lessonId) => $"{programCode}:{lessonId}";

    private static RoadmapLessonPageViewModel BuildLessonPage(ProgramRoadmap program, int lessonIndex, bool completed) =>
        new(program, program.Lessons[lessonIndex], lessonIndex + 1, program.Lessons.Count, completed, false, null, []);
}
