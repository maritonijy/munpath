using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Security;

namespace MunPath.Services.Security;

/// <summary>
/// Buffers detected signals so abusive traffic cannot force a database write
/// for every rejected request. Counts are flushed in batches by the hosted worker.
/// </summary>
public sealed class SecurityAttackCounterService
{
    private const int MaxPendingDetails = 2000;
    private const int MaxDetailsPerFlush = 500;
    private readonly ConcurrentDictionary<(string Category, string Type), long> _pending = new();
    private readonly ConcurrentQueue<SecuritySignalEventModel> _pendingDetails = new();
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SecurityAttackCounterService> _logger;

    public SecurityAttackCounterService(
        IServiceScopeFactory scopeFactory,
        ILogger<SecurityAttackCounterService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public Task RecordAsync(
        string category,
        string attackType,
        CancellationToken cancellationToken = default,
        int? userId = null,
        string? routeFeature = null,
        string? result = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _pending.AddOrUpdate((category, attackType), 1, static (_, count) => count + 1);

        if (_pendingDetails.Count < MaxPendingDetails)
        {
            _pendingDetails.Enqueue(new SecuritySignalEventModel
            {
                AttackType = Trim(attackType, 100),
                AttackCategory = Trim(category, 60),
                OccurredAtUtc = DateTimeOffset.UtcNow,
                UserId = userId,
                RouteFeature = string.IsNullOrWhiteSpace(routeFeature) ? "Request pipeline" : Trim(routeFeature, 160),
                Result = string.IsNullOrWhiteSpace(result) ? "Detected" : Trim(result, 80)
            });
        }

        return Task.CompletedTask;
    }

    public async Task FlushAsync(CancellationToken cancellationToken)
    {
        var batch = new List<KeyValuePair<(string Category, string Type), long>>();
        foreach (var entry in _pending)
        {
            if (_pending.TryRemove(entry.Key, out var count))
                batch.Add(new(entry.Key, count));
        }

        var detailBatch = new List<SecuritySignalEventModel>(MaxDetailsPerFlush);
        while (detailBatch.Count < MaxDetailsPerFlush && _pendingDetails.TryDequeue(out var detail))
            detailBatch.Add(detail);

        if (batch.Count == 0 && detailBatch.Count == 0)
            return;

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            foreach (var entry in batch)
            {
                await dbContext.Database.ExecuteSqlInterpolatedAsync($@"
                    INSERT INTO security_attack_counters
                        (attack_type, attack_category, event_count, first_detected_at_utc, last_detected_at_utc)
                    VALUES ({entry.Key.Type}, {entry.Key.Category}, {entry.Value}, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
                    ON CONFLICT (attack_type) DO UPDATE SET
                        event_count = security_attack_counters.event_count + EXCLUDED.event_count,
                        last_detected_at_utc = CURRENT_TIMESTAMP;", cancellationToken);
            }

            if (detailBatch.Count > 0)
            {
                dbContext.SecuritySignalEvents.AddRange(detailBatch);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Requeue(batch, detailBatch);
            throw;
        }
        catch (Exception exception)
        {
            Requeue(batch, detailBatch);
            _logger.LogWarning(exception, "Could not persist a batch of security counter events.");
        }
    }

    private void Requeue(
        IEnumerable<KeyValuePair<(string Category, string Type), long>> batch,
        IEnumerable<SecuritySignalEventModel> details)
    {
        foreach (var entry in batch)
            _pending.AddOrUpdate(entry.Key, entry.Value, (_, count) => count + entry.Value);

        foreach (var detail in details)
            _pendingDetails.Enqueue(detail);
    }

    private static string Trim(string? value, int maxLength)
        => string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim()[..Math.Min(value.Trim().Length, maxLength)];
}
