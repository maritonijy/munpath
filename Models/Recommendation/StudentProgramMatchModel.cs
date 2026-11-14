using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Recommendation;

[Table("student_program_matches")]
public class StudentProgramMatchModel
{
    [Key]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Required]
    [StringLength(32)]
    [Column("program_code")]
    public string ProgramCode { get; set; } = string.Empty;

    [Column("score")]
    public float Score { get; set; }
}
