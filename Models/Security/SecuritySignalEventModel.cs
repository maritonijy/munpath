using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Security;

[Table("security_signal_events")]
public sealed class SecuritySignalEventModel
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required, MaxLength(100)]
    [Column("attack_type")]
    public string AttackType { get; set; } = "";

    [Required, MaxLength(60)]
    [Column("attack_category")]
    public string AttackCategory { get; set; } = "";

    [Column("occurred_at_utc")]
    public DateTimeOffset OccurredAtUtc { get; set; }

    [Column("user_id")]
    public int? UserId { get; set; }

    [Required, MaxLength(160)]
    [Column("route_feature")]
    public string RouteFeature { get; set; } = "Request pipeline";

    [Required, MaxLength(80)]
    [Column("result")]
    public string Result { get; set; } = "Detected";
}
