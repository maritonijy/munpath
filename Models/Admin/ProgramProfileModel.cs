using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Admin;

/// <summary>
/// Editable descriptive information for a program whose label is produced by the
/// recommendation model. The program code itself is model-owned and is never edited
/// here: only the human-readable description, duration and career list change.
/// </summary>
[Table("admin_program_profiles")]
public sealed class ProgramProfileModel
{
    [Key, MaxLength(32)]
    [Column("program_code")]
    public string ProgramCode { get; set; } = string.Empty;

    [MaxLength(1200)]
    [Column("description")]
    public string? Description { get; set; }

    [MaxLength(60)]
    [Column("typical_duration")]
    public string? TypicalDuration { get; set; }

    [MaxLength(1600)]
    [Column("career_paths")]
    public string? CareerPaths { get; set; }

    [Column("updated_at_utc")]
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    [Column("updated_by_user_id")]
    public int? UpdatedByUserId { get; set; }
}
