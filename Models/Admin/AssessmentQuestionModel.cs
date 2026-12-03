using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Admin;

/// <summary>
/// One version of an assessment question. A question is never edited in place:
/// saving a change to an active question writes a new version and retires the old
/// row, so saved assessment records keep the question context they were answered
/// under. Only the active version is offered to the management preview.
/// </summary>
[Table("admin_assessment_questions")]
public sealed class AssessmentQuestionModel
{
    public const string Academic = "Academic";
    public const string Riasec = "RIASEC";
    public const string Skills = "Skills";
    public const string Situational = "Situational";

    public static readonly IReadOnlyList<string> Sections =
        [Academic, Riasec, Skills, Situational];

    [Key]
    public int Id { get; set; }

    /// <summary>Stable identifier shared by every version of the question.</summary>
    [Required, MaxLength(64)]
    [Column("question_key")]
    public string QuestionKey { get; set; } = string.Empty;

    [Column("version")]
    public int Version { get; set; } = 1;

    [Required, MaxLength(30)]
    [Column("section")]
    public string Section { get; set; } = Academic;

    [Required, MaxLength(80)]
    [Column("category")]
    public string Category { get; set; } = string.Empty;

    [Required, MaxLength(600)]
    [Column("prompt")]
    public string Prompt { get; set; } = string.Empty;

    [MaxLength(600)]
    [Column("instructions")]
    public string? Instructions { get; set; }

    [Column("order_index")]
    public int OrderIndex { get; set; }

    /// <summary>Points a fully correct answer contributes. Model input: read-only here.</summary>
    [Column("weight")]
    public int Weight { get; set; } = 1;

    /// <summary>Maximum score for the question. Model input: read-only here.</summary>
    [Column("max_score")]
    public int MaxScore { get; set; } = 2;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("is_archived")]
    public bool IsArchived { get; set; }

    [Column("created_at_utc")]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [Column("updated_at_utc")]
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    [Column("superseded_at_utc")]
    public DateTime? SupersededAtUtc { get; set; }

    [Column("updated_by_user_id")]
    public int? UpdatedByUserId { get; set; }

    public List<AssessmentQuestionOptionModel> Options { get; set; } = [];
}

[Table("admin_assessment_question_options")]
public sealed class AssessmentQuestionOptionModel
{
    [Key]
    public int Id { get; set; }

    [Column("question_id")]
    public int QuestionId { get; set; }

    [Required, MaxLength(300)]
    [Column("label")]
    public string Label { get; set; } = string.Empty;

    /// <summary>Scoring value of the choice. Model input: not editable in the admin UI.</summary>
    [Column("value")]
    public int Value { get; set; }

    [Column("is_correct")]
    public bool IsCorrect { get; set; }

    [Column("order_index")]
    public int OrderIndex { get; set; }

    public AssessmentQuestionModel Question { get; set; } = null!;
}
