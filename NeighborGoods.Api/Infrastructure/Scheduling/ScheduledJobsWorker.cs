namespace NeighborGoods.Api.Infrastructure.Scheduling;

/// <summary>
/// 在 API 內執行背景排程。僅適用於單一常駐執行個體。
/// </summary>
public sealed class ScheduledJobsWorker(
    IEnumerable<ScheduledJob> jobs,
    IServiceScopeFactory scopeFactory,
    ILogger<ScheduledJobsWorker> logger) : BackgroundService
{
    public IReadOnlyList<ScheduledJob> Jobs { get; } = jobs.ToList();

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Scheduled jobs started: {Jobs}",
            string.Join(", ", Jobs.Select(job => job.Name)));

        return Task.WhenAll(Jobs.Select(job => RunLoopAsync(job, stoppingToken)));
    }

    public async Task RunOnceAsync(ScheduledJob job, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await job.RunAsync(scope.ServiceProvider, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Scheduled job {Job} failed.", job.Name);
        }
    }

    private async Task RunLoopAsync(ScheduledJob job, CancellationToken stoppingToken)
    {
        await Task.Yield();

        try
        {
            if (job.IsOverdueAsync is not null && await IsOverdueAsync(job, stoppingToken))
            {
                await RunOnceAsync(job, stoppingToken);
            }

            var nextRunUtc = job.GetNextRunUtc(DateTime.UtcNow);
            while (!stoppingToken.IsCancellationRequested)
            {
                // Task.Delay 可能提早醒來，等到確實跨過排程時間再執行。
                for (var delay = nextRunUtc - DateTime.UtcNow; delay > TimeSpan.Zero; delay = nextRunUtc - DateTime.UtcNow)
                {
                    await Task.Delay(delay < TimeSpan.FromMilliseconds(1) ? TimeSpan.FromMilliseconds(1) : delay, stoppingToken);
                }

                await RunOnceAsync(job, stoppingToken);

                var nowUtc = DateTime.UtcNow;
                nextRunUtc = job.GetNextRunUtc(nowUtc > nextRunUtc ? nowUtc : nextRunUtc);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task<bool> IsOverdueAsync(ScheduledJob job, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            return await job.IsOverdueAsync!(
                scope.ServiceProvider,
                job.GetPreviousRunUtc(DateTime.UtcNow),
                stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Scheduled job {Job} overdue check failed.", job.Name);
            return false;
        }
    }
}
