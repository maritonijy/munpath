using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.DTOs.Recommendation;
using MunPath.Models.Recommendation;
using MunPath.Models.User;
using MunPath.Services.Preferences;
using MunPath.Services.Roadmaps;
using MunPath.Services.Recommendation;

namespace MunPath.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly PasswordHasher<UserModel> _passwordHasher;
    private readonly UserPreferenceService _preferences;

    public DashboardController(
        ApplicationDbContext dbContext,
        PasswordHasher<UserModel> passwordHasher,
        UserPreferenceService preferences)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _preferences = preferences;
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

        var preferences = CurrentPreferences();
        ViewBag.JourneyReminders = BuildJourneyReminders(preferences, matches.Count, roadmapData);

        return View(matches);
    }

    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();
        return View(await BuildSettingsAsync(userId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Profile")] SettingsProfileForm profile)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        var user = await _dbContext.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId);
        if (user is null) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["SettingsError"] = "Please check the highlighted fields and try again.";
            ViewBag.OpenProfileEditor = true;
            return View(nameof(Settings), await BuildSettingsAsync(userId, profile: profile));
        }

        user.FirstName = profile.FirstName.Trim();
        user.LastName = profile.LastName.Trim();
        await _dbContext.SaveChangesAsync();
        await RefreshSignInAsync(user);

        TempData["SettingsSuccess"] = "Your profile details were updated.";
        return RedirectToAction(nameof(Settings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordForm password)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        var user = await _dbContext.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId);
        if (user is null) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["SettingsError"] = "Please check the highlighted fields and try again.";
            return View(nameof(Settings), await BuildSettingsAsync(userId, password: password));
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(ChangePasswordForm.CurrentPassword), "Your current password is incorrect.");
            TempData["SettingsError"] = "Your current password is incorrect.";
            return View(nameof(Settings), await BuildSettingsAsync(userId, password: password));
        }

        if (string.Equals(password.NewPassword, password.CurrentPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(ChangePasswordForm.NewPassword), "Choose a password different from your current one.");
            TempData["SettingsError"] = "Choose a new password that differs from your current one.";
            return View(nameof(Settings), await BuildSettingsAsync(userId, password: password));
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, password.NewPassword);
        await _dbContext.SaveChangesAsync();
        await RefreshSignInAsync(user);

        TempData["SettingsSuccess"] = "Your password was updated successfully.";
        return RedirectToAction(nameof(Settings), null, "security");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateNotifications(
        [Bind(Prefix = "Notifications")] NotificationPreferencesForm notifications)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        var current = await _preferences.GetAsync(userId);
        await _preferences.SaveAsync(userId, notifications.ApplyTo(current));

        TempData["SettingsSuccess"] =
            "Your notification preferences were saved. They control the reminders shown inside MunPath.";
        return RedirectToAction(nameof(Settings), null, "notifications");
    }

    /// <summary>Persists the quick light/dark switch in the dashboard top bar.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickTheme(string theme, string? fontSize)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        var current = await _preferences.GetAsync(userId);
        var normalizedFontSize = string.IsNullOrWhiteSpace(fontSize)
            ? current.FontSize
            : UserPreferenceSettings.NormalizeFontSize(fontSize);
        await _preferences.SaveAsync(userId, current with
        {
            Theme = UserPreferenceSettings.NormalizeTheme(theme),
            FontSize = normalizedFontSize
        });

        return NoContent();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDisplay(
        [Bind(Prefix = "Display")] DisplayPreferencesForm display)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        if (!ModelState.IsValid)
        {
            TempData["SettingsError"] = "Please check the highlighted display settings and try again.";
            return View(nameof(Settings), await BuildSettingsAsync(userId, display: display));
        }

        var theme = display.Theme.Trim().ToLowerInvariant();
        var fontSize = display.FontSize.Trim().ToLowerInvariant();
        if (theme is not ("light" or "dark" or "system") ||
            fontSize is not ("small" or "default" or "large"))
        {
            TempData["SettingsError"] = "Choose one of the available themes and font sizes.";
            return View(nameof(Settings), await BuildSettingsAsync(userId, display: display));
        }

        var current = await _preferences.GetAsync(userId);
        await _preferences.SaveAsync(userId, current with { Theme = theme, FontSize = fontSize });

        TempData["SettingsSuccess"] =
            "Your display preferences were saved. They apply on your next page and when you sign in again.";
        return RedirectToAction(nameof(Settings), null, "display");
    }

    /// <summary>Downloads the student's saved assessments as a spreadsheet-friendly CSV.</summary>
    [HttpGet("/Dashboard/ExportAssessmentHistory")]
    public async Task<IActionResult> ExportAssessmentHistory()
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        var rows = await _dbContext.AssessmentHistory.AsNoTracking()
            .Where(row => row.UserId == userId)
            .OrderByDescending(row => row.CompletedAtUtc)
            .ToListAsync();
        if (rows.Count == 0)
        {
            TempData["SettingsError"] = "Complete an assessment first, then you can download your history.";
            return RedirectToAction(nameof(Settings));
        }

        var csv = new StringBuilder();
        csv.Append('\uFEFF');
        csv.AppendLine("Completed (local),Assessment,SHS strand,Program 1,Match 1,Program 2,Match 2,Program 3,Match 3");

        foreach (var row in rows)
        {
            var request = Deserialize<RecommendationRequestDto>(row.AnswersJson);
            var programs = Deserialize<List<ProgramScore>>(row.RecommendationsJson) ?? [];
            var cells = new List<string>
            {
                DateTime.SpecifyKind(row.CompletedAtUtc, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                row.AssessmentType,
                string.IsNullOrWhiteSpace(request?.SHSStrand) || request.SHSStrand == "UNSPECIFIED"
                    ? "Not specified"
                    : request.SHSStrand
            };

            for (var index = 0; index < 3; index++)
            {
                var program = programs.ElementAtOrDefault(index);
                cells.Add(program is null ? string.Empty : ProgramDisplayCatalog.GetName(program.Program));
                cells.Add(program is null ? string.Empty : $"{Math.Round(program.Score * 100)}%");
            }

            csv.AppendLine(string.Join(',', cells.Select(EscapeCsv)));
        }

        return File(
            Encoding.UTF8.GetBytes(csv.ToString()),
            "text/csv",
            $"MunPath_Assessment_History_{DateTime.Now:yyyy-MM-dd}.csv");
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
    public async Task<IActionResult> ConfirmDeleteProfile()
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();
        ViewBag.RequiresPassword = !await _dbContext.ExternalLogins.AnyAsync(login => login.UserId == userId);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProfile(bool confirmDeletion, string? password)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        if (!confirmDeletion)
        {
            ViewBag.RequiresPassword = !await _dbContext.ExternalLogins.AnyAsync(login => login.UserId == userId);
            ViewBag.ConfirmationError = "Please confirm that you want to permanently delete your profile.";
            return View("ConfirmDeleteProfile");
        }

        var user = await _dbContext.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId);
        if (user is null) return NotFound();

        // Accounts that only sign in through Google or Facebook never chose a MunPath
        // password, so the checkbox is the only confirmation available for them.
        var hasExternalLogin = await _dbContext.ExternalLogins.AnyAsync(login => login.UserId == userId);
        if (!hasExternalLogin)
        {
            ViewBag.RequiresPassword = true;
            if (string.IsNullOrWhiteSpace(password))
            {
                ViewBag.ConfirmationError = "Enter your password to confirm that you want to delete your account.";
                return View("ConfirmDeleteProfile");
            }

            if (_passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
            {
                ViewBag.ConfirmationError = "That password is incorrect. Your account was not deleted.";
                return View("ConfirmDeleteProfile");
            }
        }

        var deletedCount = await _dbContext.Users
            .Where(candidate => candidate.Id == userId)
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

    private async Task<SettingsPageViewModel> BuildSettingsAsync(
        int userId,
        SettingsProfileForm? profile = null,
        ChangePasswordForm? password = null,
        NotificationPreferencesForm? notifications = null,
        DisplayPreferencesForm? display = null)
    {
        var preferences = await _preferences.GetAsync(userId);
        var user = await _dbContext.Users.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Id == userId)
            ?? throw new InvalidOperationException("The signed-in account no longer exists.");
        var hasExternalLogin = await _dbContext.ExternalLogins.AsNoTracking()
            .AnyAsync(login => login.UserId == userId);
        var memberSince = await _dbContext.EmailVerifications.AsNoTracking()
            .Where(verification => verification.UserId == userId)
            .OrderBy(verification => verification.CreatedAtUtc)
            .Select(verification => (DateTime?)verification.CreatedAtUtc)
            .FirstOrDefaultAsync();
        var strand = await _dbContext.studentAcademicRecords.AsNoTracking()
            .Where(record => record.UserId == userId)
            .Select(record => record.Strand)
            .SingleOrDefaultAsync();

        var assessments = _dbContext.AssessmentHistory.AsNoTracking()
            .Where(row => row.UserId == userId);
        var assessmentCount = await assessments.CountAsync();
        var latestAssessment = await assessments
            .OrderByDescending(row => row.CompletedAtUtc)
            .Select(row => (DateTime?)row.CompletedAtUtc)
            .FirstOrDefaultAsync();
        var topProgram = await _dbContext.StudentProgramMatches.AsNoTracking()
            .Where(match => match.UserId == userId)
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.ProgramCode)
            .Select(match => match.ProgramCode)
            .FirstOrDefaultAsync();

        return new SettingsPageViewModel
        {
            Profile = profile ?? new SettingsProfileForm { FirstName = user.FirstName, LastName = user.LastName },
            Password = password ?? new ChangePasswordForm(),
            Notifications = notifications ?? NotificationPreferencesForm.From(preferences),
            Display = display ?? DisplayPreferencesForm.From(preferences),
            Account = new SettingsAccountSummary(
                user.Email,
                user.EmailVerified,
                user.RoleName,
                hasExternalLogin,
                AsUtc(memberSince),
                strand,
                AsUtc(latestAssessment),
                assessmentCount,
                string.IsNullOrWhiteSpace(topProgram) ? null : ProgramDisplayCatalog.GetName(topProgram))
        };
    }

    private UserPreferenceSettings CurrentPreferences() =>
        HttpContext.Items[UserPreferenceService.HttpItemKey] as UserPreferenceSettings
        ?? UserPreferenceSettings.Defaults;

    private List<JourneyReminderViewModel> BuildJourneyReminders(
        UserPreferenceSettings preferences,
        int matchCount,
        (List<RoadmapProgramCard> Programs, HashSet<string> CompletedLessons, int ExperiencePoints) roadmapData)
    {
        var reminders = new List<JourneyReminderViewModel>();

        if (preferences.AssessmentReminders && matchCount == 0)
        {
            reminders.Add(new JourneyReminderViewModel(
                "Start your career interest assessment",
                "Answer 33 short steps about your strand, subject confidence, interests, and skills to see which programs may fit you.",
                "Start assessment",
                Url.Action("Index", "Recommendation") ?? "/Recommendation"));
        }

        var activeProgram = roadmapData.Programs
            .FirstOrDefault(program => program.CompletedLessonCount < program.Roadmap.Lessons.Count);

        if (preferences.RoadmapProgress && activeProgram is not null)
        {
            var remaining = activeProgram.Roadmap.Lessons.Count - activeProgram.CompletedLessonCount;
            reminders.Add(new JourneyReminderViewModel(
                "Keep your roadmap moving",
                $"{activeProgram.CompletedLessonCount} of {activeProgram.Roadmap.Lessons.Count} lessons completed in {ProgramDisplayCatalog.GetName(activeProgram.Roadmap.Code)}. {(remaining == 1 ? "1 lesson" : $"{remaining} lessons")} to go.",
                "Open roadmaps",
                Url.Action(nameof(Roadmaps)) ?? "/Dashboard/Roadmaps"));
        }

        if (preferences.LessonUnlocked && activeProgram is not null && activeProgram.CompletedLessonCount > 0)
        {
            var nextLesson = activeProgram.Roadmap.Lessons[activeProgram.CompletedLessonCount];
            reminders.Add(new JourneyReminderViewModel(
                $"Lesson {activeProgram.CompletedLessonCount + 1} is unlocked",
                $"{nextLesson.Title} is ready in {ProgramDisplayCatalog.GetName(activeProgram.Roadmap.Code)}.",
                "Open lesson",
                Url.Action(nameof(Lesson), new
                {
                    programCode = activeProgram.Roadmap.Code,
                    lessonId = nextLesson.Id
                }) ?? "/Dashboard"));
        }

        var completedLessons = roadmapData.Programs.Sum(program => program.CompletedLessonCount);
        if (preferences.LearningUpdates && completedLessons > 0)
        {
            var totalLessons = roadmapData.Programs.Sum(program => program.Roadmap.Lessons.Count);
            var percent = totalLessons == 0 ? 0 : (int)Math.Round(completedLessons * 100.0 / totalLessons);
            reminders.Add(new JourneyReminderViewModel(
                "Your learning progress",
                $"{completedLessons} of {totalLessons} roadmap lessons complete ({percent}%). You have earned {roadmapData.ExperiencePoints} XP.",
                "See your progress",
                "#learning-progress-title"));
        }

        return reminders;
    }

    private static DateTime? AsUtc(DateTime? value) =>
        value is null ? null : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);

    private async Task RefreshSignInAsync(UserModel user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.RoleName)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    }

    private static T? Deserialize<T>(string json) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string EscapeCsv(string value) =>
        value.Contains(",") || value.Contains('"') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;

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
