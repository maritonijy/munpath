using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Admin;

/// <summary>A program that an institution currently lists as an offering.</summary>
[Table("admin_school_program_offerings")]
public sealed class SchoolProgramOfferingModel
{
    [Key]
    public int Id { get; set; }

    [Column("school_id")]
    public int SchoolId { get; set; }

    [Required, MaxLength(32)]
    [Column("program_code")]
    public string ProgramCode { get; set; } = string.Empty;

    [MaxLength(600)]
    [Column("detail")]
    public string? Detail { get; set; }

    [Column("created_at_utc")]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [Column("updated_at_utc")]
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public SchoolModel? School { get; set; }
}
