namespace MunPath.Services.Security;

public sealed class SecurityAttackCounterFlushService : BackgroundService
{
    private readonly SecurityAttackCounterService _counter;
    private readonly ILogger<SecurityAttackCounterFlushService> _logger;

    public SecurityAttackCounterFlushService(
        SecurityAttackCounterService counter,
        ILogger<SecurityAttackCounterFlushService> logger)
    {
        _counter = counter;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await _counter.FlushAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown.
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The security counter flush worker stopped unexpectedly.");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _counter.FlushAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
