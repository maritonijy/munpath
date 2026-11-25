using System.ComponentModel.DataAnnotations;

namespace MunPath.Models.User;

public sealed record SettingsAccountSummary(
    string Email,
    bool EmailVerified,
    string RoleName,
    bool HasExternalLogin,
    DateTime? MemberSinceUtc,
    string? Strand,
    DateTime? LatestAssessmentUtc,
    int AssessmentCount,
    string? TopProgramName);

public sealed class SettingsPageViewModel
{
    public SettingsProfileForm Profile { get; init; } = new();
    public ChangePasswordForm Password { get; init; } = new();
    public NotificationPreferencesForm Notifications { get; init; } = new();
    public DisplayPreferencesForm Display { get; init; } = new();
    public SettingsAccountSummary Account { get; init; } = new(
        string.Empty, false, string.Empty, false, null, null, null, 0, null);
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public bool HasProfilePicture { get; init; }
}

public class SettingsProfileForm
{
    [Required(ErrorMessage = "Enter your first name.")]
    [StringLength(50, ErrorMessage = "First name must be 50 characters or fewer.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your last name.")]
    [StringLength(50, ErrorMessage = "Last name must be 50 characters or fewer.")]
    public string LastName { get; set; } = string.Empty;
}

public class ChangePasswordForm
{
    [Required(ErrorMessage = "Enter your current password.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a new password.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Re-enter the new password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "The new passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class NotificationPreferencesForm
{
    public bool AssessmentReminders { get; set; } = true;
    public bool RoadmapProgress { get; set; } = true;
    public bool LessonUnlocked { get; set; } = true;
    public bool LearningUpdates { get; set; } = true;

    public static NotificationPreferencesForm From(UserPreferenceSettings settings) => new()
    {
        AssessmentReminders = settings.AssessmentReminders,
        RoadmapProgress = settings.RoadmapProgress,
        LessonUnlocked = settings.LessonUnlocked,
        LearningUpdates = settings.LearningUpdates
    };

    public UserPreferenceSettings ApplyTo(UserPreferenceSettings settings) => settings with
    {
        AssessmentReminders = AssessmentReminders,
        RoadmapProgress = RoadmapProgress,
        LessonUnlocked = LessonUnlocked,
        LearningUpdates = LearningUpdates
    };
}

public class DisplayPreferencesForm
{
    [Required(ErrorMessage = "Choose a theme.")]
    public string Theme { get; set; } = UserPreferenceSettings.DefaultTheme;

    [Required(ErrorMessage = "Choose a font size.")]
    public string FontSize { get; set; } = UserPreferenceSettings.DefaultFontSize;

    public static DisplayPreferencesForm From(UserPreferenceSettings settings) => new()
    {
        Theme = settings.Theme,
        FontSize = settings.FontSize
    };

    public UserPreferenceSettings ApplyTo(UserPreferenceSettings settings) => settings with
    {
        Theme = UserPreferenceSettings.NormalizeTheme(Theme),
        FontSize = UserPreferenceSettings.NormalizeFontSize(FontSize)
    };
}
