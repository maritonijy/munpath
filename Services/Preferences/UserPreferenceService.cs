using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.User;

namespace MunPath.Services.Preferences;

public sealed class UserPreferenceService
{
    /// <summary>Key used to share the loaded preferences with the current request.</summary>
    public const string HttpItemKey = "MunPath.UserPreferences";

    private readonly ApplicationDbContext _db;

    public UserPreferenceService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<UserPreferenceSettings> GetAsync(int userId, CancellationToken cancellationToken = default)
    {
        var row = await _db.UserPreferences.AsNoTracking()
            .SingleOrDefaultAsync(preference => preference.UserId == userId, cancellationToken);
        if (row is null) return UserPreferenceSettings.Defaults;

        return new UserPreferenceSettings(
            row.NotifyAssessmentReminders,
            row.NotifyRoadmapProgress,
            row.NotifyLessonUnlocked,
            row.NotifyLearningUpdates,
            UserPreferenceSettings.NormalizeTheme(row.Theme),
            UserPreferenceSettings.NormalizeFontSize(row.FontSize));
    }

    public async Task SaveAsync(
        int userId,
        UserPreferenceSettings settings,
        CancellationToken cancellationToken = default)
    {
        var row = await _db.UserPreferences
            .SingleOrDefaultAsync(preference => preference.UserId == userId, cancellationToken);
        if (row is null)
        {
            row = new UserPreferenceModel { UserId = userId };
            _db.UserPreferences.Add(row);
        }

        row.NotifyAssessmentReminders = settings.AssessmentReminders;
        row.NotifyRoadmapProgress = settings.RoadmapProgress;
        row.NotifyLessonUnlocked = settings.LessonUnlocked;
        row.NotifyLearningUpdates = settings.LearningUpdates;
        row.Theme = UserPreferenceSettings.NormalizeTheme(settings.Theme);
        row.FontSize = UserPreferenceSettings.NormalizeFontSize(settings.FontSize);
        row.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
    }
}
