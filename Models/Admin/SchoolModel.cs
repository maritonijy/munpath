using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Admin;

/// <summary>
/// A participating school (senior high school or college) that students can name
/// when they register. Administrators manage this list; recommendations by school
/// are reported against these records.
/// </summary>
[Table("admin_schools")]
public sealed class SchoolModel
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(160)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    [Column("sector")]
    public string Sector { get; set; } = "Private";

    [Required, MaxLength(20)]
    [Column("institution_type")]
    public string InstitutionType { get; set; } = "High school";

    [MaxLength(240)]
    [Column("address")]
    public string? Address { get; set; }

    [MaxLength(200)]
    [Column("website")]
    public string? Website { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at_utc")]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [Column("updated_at_utc")]
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
