using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Admin;

/// <summary>
/// Append-only record of administrative and security-relevant activity. There is no
/// edit or delete action for these rows anywhere in the application.
/// </summary>
[Table("admin_activity_logs")]
public sealed class AdminActivityLogModel
{
    public const string Registration = "Registration";
    public const string Assessment = "Assessment";
    public const string Question = "Assessment questions";
    public const string Program = "Programs";
    public const string Lesson = "Roadmaps";
    public const string Account = "Accounts";
    public const string Report = "Reports";
    public const string Security = "Security";

    [Key]
    public int Id { get; set; }

    [Column("actor_user_id")]
    public int? ActorUserId { get; set; }

    [Required, MaxLength(120)]
    [Column("actor_name")]
    public string ActorName { get; set; } = "System";

    [MaxLength(40)]
    [Column("actor_role")]
    public string ActorRole { get; set; } = "System";

    [Required, MaxLength(40)]
    [Column("category")]
    public string Category { get; set; } = Registration;

    [Required, MaxLength(80)]
    [Column("action")]
    public string Action { get; set; } = string.Empty;

    [Required, MaxLength(600)]
    [Column("description")]
    public string Description { get; set; } = string.Empty;

    [MaxLength(60)]
    [Column("entity_type")]
    public string? EntityType { get; set; }

    [MaxLength(60)]
    [Column("entity_id")]
    public string? EntityId { get; set; }

    [Column("created_at_utc")]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
