using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Recommendation;

[Table("student_roadmap_progress")]
public class StudentRoadmapProgressModel
{
    [Key]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Required]
    [StringLength(32)]
    [Column("program_code")]
    public string ProgramCode { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Column("lesson_id")]
    public string LessonId { get; set; } = string.Empty;

    [Column("completed_at_utc")]
    public DateTimeOffset CompletedAtUtc { get; set; }

    [Column("experience_points")]
    public int ExperiencePoints { get; set; }
}
