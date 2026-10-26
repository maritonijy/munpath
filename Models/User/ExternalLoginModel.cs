using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.User;

[Table("external_logins")]
public class ExternalLoginModel
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    [Column("provider")]
    public string Provider { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    [Column("provider_key")]
    public string ProviderKey { get; set; } = string.Empty;

    [Column("user_id")]
    public int UserId { get; set; }

    public UserModel User { get; set; } = null!;
}
