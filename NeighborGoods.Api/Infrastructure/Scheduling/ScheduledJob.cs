namespace NeighborGoods.Api.Infrastructure.Scheduling;

/// <summary>
/// 以 UTC 對齊的固定週期排程。例如 Interval 為 1 天、Offset 為 2 小時，即每天 02:00 UTC 執行。
/// </summary>
public sealed record ScheduledJob(
    string Name,
    TimeSpan Interval,
    Func<IServiceProvider, CancellationToken, Task> RunAsync,
    TimeSpan Offset = default,
    Func<IServiceProvider, DateTime, CancellationToken, Task<bool>>? IsOverdueAsync = null)
{
    public DateTime GetPreviousRunUtc(DateTime nowUtc)
    {
        var elapsed = (nowUtc - DateTime.UnixEpoch - Offset).Ticks;
        var slots = elapsed / Interval.Ticks;
        return DateTime.UnixEpoch + Offset + TimeSpan.FromTicks(slots * Interval.Ticks);
    }

    public DateTime GetNextRunUtc(DateTime nowUtc) => GetPreviousRunUtc(nowUtc) + Interval;
}
