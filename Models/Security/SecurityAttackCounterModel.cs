using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MunPath.Models.Security;

[Table("security_attack_counters")]
public sealed class SecurityAttackCounterModel
{
    [Key, MaxLength(100)]
    [Column("attack_type")]
    public string AttackType { get; set; } = "";

    [Required, MaxLength(60)]
    [Column("attack_category")]
    public string AttackCategory { get; set; } = "";

    [Column("event_count")]
    public long EventCount { get; set; }

    [Column("first_detected_at_utc")]
    public DateTimeOffset FirstDetectedAtUtc { get; set; }

    [Column("last_detected_at_utc")]
    public DateTimeOffset LastDetectedAtUtc { get; set; }
}

public sealed record SecurityCountersPageViewModel(
    long TotalEvents,
    IReadOnlyList<SecurityAttackCounterModel> Counters,
    IReadOnlyList<SecuritySignalEventRowViewModel> Events,
    IReadOnlyList<string> Categories,
    string? SelectedCategory,
    DateOnly? From,
    DateOnly? To);

public sealed record SecuritySignalEventRowViewModel(
    long Id,
    string AttackType,
    string AttackCategory,
    string OccurredAtDisplay,
    string Account,
    string Result,
    string RouteFeature,
    string Location);
