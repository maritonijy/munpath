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
using MunPath.Services.Roadmaps;
using MunPath.Services.Recommendation;

namespace MunPath.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private const long MaxProfilePictureBytes = 5 * 1024 * 1024;
    private readonly ApplicationDbContext _dbContext;
    private readonly PasswordHasher<UserModel> _passwordHasher;

    public DashboardController(
        ApplicationDbContext dbContext,
        PasswordHasher<UserModel> passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<IActionResult> Index()
    {
        // The dashboard home is student-oriented; administrators get their own.
        if (User.IsInRole("Admin"))
        {
            return RedirectToAction("Index", "AdminDashboard");
        }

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

        var roadmapData = await LoadTopRoadmapsAsync(userId, matches);
        ViewBag.RoadmapCompletedLessons = roadmapData.Programs.Sum(program => program.CompletedLessonCount);
        ViewBag.RoadmapTotalLessons = roadmapData.Programs.Sum(program => program.Roadmap.Lessons.Count);
        ViewBag.RoadmapExperiencePoints = roadmapData.ExperiencePoints;

        return View(matches);
    }

    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();
        return await SettingsViewAsync(userId);
    }

    [HttpGet]
    public async Task<IActionResult> ExportAssessmentHistory(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        var rows = await _dbContext.AssessmentHistory.AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.CompletedAtUtc)
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder("Completed at (UTC),Assessment,Strand,Top program matches\r\n");
        foreach (var row in rows)
        {
            var request = JsonSerializer.Deserialize<RecommendationRequestDto>(row.AnswersJson);
            var recommendations = JsonSerializer.Deserialize<List<ProgramScore>>(row.RecommendationsJson) ?? [];
            var topMatches = string.Join("; ", recommendations
                .OrderByDescending(item => item.Score)
                .Take(3)
                .Select(item => $"{item.Program} ({item.Score:P0})"));

            csv.Append(CsvField(row.CompletedAtUtc.ToString("O"))).Append(',')
                .Append(CsvField(row.AssessmentType)).Append(',')
                .Append(CsvField(request?.SHSStrand ?? string.Empty)).Append(',')
                .Append(CsvField(topMatches)).Append("\r\n");
        }

        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),
            "text/csv", "MunPath_Assessment_History.csv");
    }

    private static string CsvField(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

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
            return await SettingsViewAsync(userId, profile);
        }

        user.FirstName = profile.FirstName.Trim();
        user.LastName = profile.LastName.Trim();
        await _dbContext.SaveChangesAsync();

        TempData["SettingsSuccess"] = "Your profile details were updated.";
        return RedirectToAction(nameof(Settings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxProfilePictureBytes + 64 * 1024)]
    public async Task<IActionResult> UploadProfilePicture(IFormFile? profilePicture, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        if (profilePicture is null || profilePicture.Length == 0)
        {
            TempData["SettingsError"] = "Choose a photo to upload.";
            return RedirectToAction(nameof(Settings), new { section = "profile" });
        }

        if (profilePicture.Length > MaxProfilePictureBytes)
        {
            TempData["SettingsError"] = "Choose a photo smaller than 5 MB.";
            return RedirectToAction(nameof(Settings), new { section = "profile" });
        }

        await using var stream = new MemoryStream();
        await profilePicture.CopyToAsync(stream, cancellationToken);
        var image = stream.ToArray();
        if (GetProfilePictureContentType(image) is null)
        {
            TempData["SettingsError"] = "Use a JPEG, PNG, or WebP image.";
            return RedirectToAction(nameof(Settings), new { section = "profile" });
        }

        var user = await _dbContext.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null) return NotFound();

        user.ProfilePicture = image;
        await _dbContext.SaveChangesAsync(cancellationToken);
        TempData["SettingsSuccess"] = "Your profile photo was updated.";
        return RedirectToAction(nameof(Settings), new { section = "profile" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveProfilePicture(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        var user = await _dbContext.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null) return NotFound();

        user.ProfilePicture = null;
        await _dbContext.SaveChangesAsync(cancellationToken);
        TempData["SettingsSuccess"] = "Your profile photo was removed.";
        return RedirectToAction(nameof(Settings), new { section = "profile" });
    }

    [HttpGet]
    public async Task<IActionResult> ProfilePicture(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();

        var image = await _dbContext.Users.AsNoTracking()
            .Where(candidate => candidate.Id == userId)
            .Select(candidate => candidate.ProfilePicture)
            .SingleOrDefaultAsync(cancellationToken);
        if (image is null) return NotFound();

        Response.Headers.CacheControl = "no-store";
        return File(image, GetProfilePictureContentType(image) ?? "application/octet-stream");
    }

    private static string? GetProfilePictureContentType(byte[] image)
    {
        if (image.Length >= 8 && image.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return "image/png";
        if (image.Length >= 3 && image[0] == 0xFF && image[1] == 0xD8 && image[2] == 0xFF)
            return "image/jpeg";
        if (image.Length >= 12 && image.AsSpan(0, 4).SequenceEqual("RIFF"u8) && image.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return "image/webp";
        return null;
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
            return await SettingsViewAsync(userId);
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(ChangePasswordForm.CurrentPassword), "Your current password is incorrect.");
            TempData["SettingsError"] = "Your current password is incorrect.";
            return await SettingsViewAsync(userId);
        }

        if (string.Equals(password.NewPassword, password.CurrentPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(ChangePasswordForm.NewPassword), "Choose a password different from your current one.");
            TempData["SettingsError"] = "Choose a new password that differs from your current one.";
            return await SettingsViewAsync(userId);
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, password.NewPassword);
        await _dbContext.SaveChangesAsync();

        TempData["SettingsSuccess"] = "Your password was updated successfully.";
        return RedirectToAction(nameof(Settings), null, "security");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ValidateCurrentPassword([FromForm] string currentPassword)
    {
        if (!TryGetCurrentUserId(out var userId)) return Forbid();
        if (string.IsNullOrEmpty(currentPassword))
        {
            return Json(new { valid = false, message = "Enter your current password." });
        }

        var user = await _dbContext.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId);
        if (user is null) return NotFound();

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword);
        return Json(result != PasswordVerificationResult.Failed
            ? new { valid = true, message = string.Empty }
            : new { valid = false, message = "Your current password is incorrect." });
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
                ExperiencePoints = 50
            });
            await _dbContext.SaveChangesAsync();
        }

        if (lessonIndex + 1 < program.Lessons.Count)
        {
            TempData["LessonPassed"] = progressExists
                ? "Perfect score! You already earned XP for this lesson. The next lesson is unlocked."
                : $"Perfect score! You earned +50 XP, and the next lesson is now unlocked.";
            return RedirectToAction(nameof(Lesson), new
            {
                programCode = program.Code,
                lessonId = program.Lessons[lessonIndex + 1].Id
            });
        }

        TempData["RoadmapCompleted"] = progressExists
            ? "Roadmap complete! You passed every lesson quiz for this program."
            : $"Roadmap complete! You earned +50 XP and passed every lesson quiz for this program.";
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

    private async Task<IActionResult> SettingsViewAsync(int userId, SettingsProfileForm? profile = null)
    {
        var user = await _dbContext.Users.AsNoTracking()
            .Where(candidate => candidate.Id == userId)
            .Select(candidate => new
            {
                candidate.FirstName,
                candidate.LastName,
                candidate.Email,
                candidate.EmailVerified,
                candidate.RoleName,
                HasProfilePicture = candidate.ProfilePicture != null
            })
            .SingleOrDefaultAsync();
        if (user is null) return NotFound();

        var assessmentCount = await _dbContext.AssessmentHistory
            .CountAsync(item => item.UserId == userId);
        var hasExternalLogin = await _dbContext.ExternalLogins
            .AnyAsync(login => login.UserId == userId);
        var model = new SettingsPageViewModel
        {
            Profile = profile ?? new SettingsProfileForm
            {
                FirstName = user.FirstName,
                LastName = user.LastName
            },
            FirstName = user.FirstName,
            LastName = user.LastName,
            HasProfilePicture = user.HasProfilePicture,
            Account = new SettingsAccountSummary(
                user.Email,
                user.EmailVerified,
                user.RoleName,
                hasExternalLogin,
                null,
                null,
                null,
                assessmentCount,
                null)
        };
        return View(nameof(Settings), model);
    }

    private async Task<(List<RoadmapProgramCard> Programs, HashSet<string> CompletedLessons, int ExperiencePoints)> LoadTopRoadmapsAsync(
        int userId,
        IReadOnlyList<ProgramScore>? existingMatches = null)
    {
        var matches = existingMatches ?? await _dbContext.StudentProgramMatches
            .Where(match => match.UserId == userId)
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.ProgramCode)
            .Take(3)
            .Select(match => new ProgramScore(match.ProgramCode, match.Score))
            .ToListAsync();

        var programCodes = matches.Take(3).Select(match => match.Program).ToArray();
        var progress = await _dbContext.StudentRoadmapProgress
            .Where(item => item.UserId == userId && programCodes.Contains(item.ProgramCode))
            .Select(item => new { item.ProgramCode, item.LessonId, item.ExperiencePoints })
            .ToListAsync();
        var completedLessons = progress
            .Select(item => ProgressKey(item.ProgramCode, item.LessonId))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var programsTemp = matches.Take(3)
            .Select(match => new
            {
                Match = match,
                Roadmap = ProgramRoadmapCatalog.Get(match.Program)
            })
            .Where(item => item.Roadmap != null)
            .Select(item => new RoadmapProgramCard(
                item.Roadmap!,
                (int)Math.Round(item.Match.Score * 100),
                item.Roadmap!.Lessons.Count(lesson => completedLessons.Contains(ProgressKey(item.Roadmap.Code, lesson.Id)))));

        var programs = programsTemp.ToList();

        return (programs, completedLessons, progress.Sum(item => item.ExperiencePoints));
    }

    private static int FindLessonIndex(ProgramRoadmap program, string lessonId) =>
        program.Lessons.ToList().FindIndex(lesson => string.Equals(lesson.Id, lessonId, StringComparison.OrdinalIgnoreCase));

    private static string ProgressKey(string programCode, string lessonId) =>
        $"${ProgramDisplayCatalog.Normalize(programCode)}:{lessonId}";

    private static RoadmapLessonPageViewModel BuildLessonPage(ProgramRoadmap program, int lessonIndex, bool completed) =>
        new(program, program.Lessons[lessonIndex], lessonIndex + 1, program.Lessons.Count, completed, false, null, []);
}
