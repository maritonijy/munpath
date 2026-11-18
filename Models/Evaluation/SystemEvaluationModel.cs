using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Evaluation;

[Table("system_evaluations")]
public sealed class SystemEvaluationModel
{
    public int Id { get; set; }

    [Required, MaxLength(30)]
    [Column("respondent_type")]
    public string RespondentType { get; set; } = "";

    [Required, MaxLength(120)]
    [Column("respondent_name")]
    public string RespondentName { get; set; } = "";

    [Required, MaxLength(120)]
    [Column("position")]
    public string Position { get; set; } = "";

    [Column("evaluation_date", TypeName = "date")]
    public DateOnly EvaluationDate { get; set; }

    [Required]
    [Column("ratings_json", TypeName = "text")]
    public string RatingsJson { get; set; } = "[]";

    [Column("comments")]
    public string? Comments { get; set; }

    [Column("action_taken")]
    public string? ActionTaken { get; set; }

    [MaxLength(60)]
    [Column("overall_recommendation")]
    public string? OverallRecommendation { get; set; }

    [Column("submitted_at_utc")]
    public DateTimeOffset SubmittedAtUtc { get; set; }
}
