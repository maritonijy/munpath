using System.Security.Claims;
using MunPath.Data;
using MunPath.Models.Admin;

namespace MunPath.Services.Admin;

/// <summary>
/// Writes the append-only administrative activity trail. The acting user is read
/// from the signed-in principal, never from the request body.
/// </summary>
public sealed class AdminActivityLogger
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AdminActivityLogger(ApplicationDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(
        string category,
        string action,
        string description,
        string? entityType = null,
        string? entityId = null,
        string? actorName = null,
        string? actorRole = null,
        CancellationToken cancellationToken = default)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var idValue = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        int? actorId = int.TryParse(idValue, out var parsed) ? parsed : null;

        _db.AdminActivityLogs.Add(new AdminActivityLogModel
        {
            ActorUserId = actorId,
            ActorName = Truncate(actorName ?? user?.Identity?.Name ?? "System", 120),
            ActorRole = Truncate(actorRole ?? "System", 40),
            Category = category,
            Action = Truncate(action, 80),
            Description = Truncate(description, 600),
            EntityType = TruncateNullable(entityType, 60),
            EntityId = TruncateNullable(entityId, 60),
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static string Truncate(string value, int length) =>
        value.Length <= length ? value : value[..length];

    private static string? TruncateNullable(string? value, int length) =>
        value is null ? null : Truncate(value, length);
}
