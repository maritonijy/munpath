using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Recommendation;

[Table("assessment_history")]
public class AssessmentHistoryModel
{
    [Key]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Required, StringLength(100)]
    [Column("assessment_type")]
    public string AssessmentType { get; set; } = "Career Interest Assessment";

    [Required]
    [Column("completed_at_utc")]
    public DateTime CompletedAtUtc { get; set; }

    [Required]
    [Column("answers_json", TypeName = "jsonb")]
    public string AnswersJson { get; set; } = "{}";

    [Required]
    [Column("interest_profile_json", TypeName = "jsonb")]
    public string InterestProfileJson { get; set; } = "{}";

    [Required]
    [Column("recommendations_json", TypeName = "jsonb")]
    public string RecommendationsJson { get; set; } = "[]";
}
