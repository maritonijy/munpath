using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.User;

/// <summary>
/// Stores the account preferences a student can change from Settings. These live
/// in the database so they survive sign-out and apply on every device.
/// </summary>
[Table("user_preferences")]
public class UserPreferenceModel
{
    [Key]
    [Column("user_id")]
    public int UserId { get; set; }

    [Column("notify_assessment_reminders")]
    public bool NotifyAssessmentReminders { get; set; } = true;

    [Column("notify_roadmap_progress")]
    public bool NotifyRoadmapProgress { get; set; } = true;

    [Column("notify_lesson_unlocked")]
    public bool NotifyLessonUnlocked { get; set; } = true;

    [Column("notify_learning_updates")]
    public bool NotifyLearningUpdates { get; set; } = true;

    [Required]
    [StringLength(10)]
    [Column("theme")]
    public string Theme { get; set; } = UserPreferenceSettings.DefaultTheme;

    [Required]
    [StringLength(10)]
    [Column("font_size")]
    public string FontSize { get; set; } = UserPreferenceSettings.DefaultFontSize;

    [Column("updated_at_utc")]
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// The effective preferences for one account. Missing rows fall back to these
/// defaults, so no account needs a row before it first changes a setting.
/// </summary>
public sealed record UserPreferenceSettings(
    bool AssessmentReminders,
    bool RoadmapProgress,
    bool LessonUnlocked,
    bool LearningUpdates,
    string Theme,
    string FontSize)
{
    public const string DefaultTheme = "system";
    public const string DefaultFontSize = "default";

    public static UserPreferenceSettings Defaults { get; } =
        new(true, true, true, true, DefaultTheme, DefaultFontSize);

    public static string NormalizeTheme(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "light" => "light",
        "dark" => "dark",
        _ => DefaultTheme
    };

    public static string NormalizeFontSize(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "small" => "small",
        "large" => "large",
        _ => DefaultFontSize
    };
}
