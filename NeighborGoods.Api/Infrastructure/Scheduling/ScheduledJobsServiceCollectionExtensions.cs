using Microsoft.EntityFrameworkCore;
using NeighborGoods.Workers.Line;
using NeighborGoods.Workers.Listings;
using NeighborGoods.Workers.PurchaseRequests;

namespace NeighborGoods.Api.Infrastructure.Scheduling;

public static class ScheduledJobsServiceCollectionExtensions
{
    public static IServiceCollection AddScheduledJobs(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var options = configuration.GetSection(ScheduledJobsOptions.SectionName).Get<ScheduledJobsOptions>()
            ?? new ScheduledJobsOptions();

        if (!(options.Enabled ?? environment.IsProduction()))
        {
            return services;
        }

        foreach (var job in CreateJobs(options))
        {
            services.AddSingleton(job);
        }

        services.AddHostedService<ScheduledJobsWorker>();
        return services;
    }

    public static IReadOnlyList<ScheduledJob> CreateJobs(ScheduledJobsOptions options)
    {
        var jobs = new List<ScheduledJob>
        {
            new(
                "UnreadMessageEmail",
                TimeSpan.FromMinutes(1),
                (sp, ct) => sp.GetRequiredService<UnreadMessageEmailNotificationJob>().RunOnceAsync(ct)),
            new(
                "UnreadMessageLine",
                TimeSpan.FromMinutes(10),
                (sp, ct) => sp.GetRequiredService<UnreadMessageLineNotificationJob>().RunOnceAsync(ct)),
            new(
                "LinePreferencePush",
                TimeSpan.FromMinutes(5),
                (sp, ct) => sp.GetRequiredService<LinePreferencePushJob>().RunOnceAsync(ct)),
            new(
                "PurchaseRequestExpiration",
                TimeSpan.FromMinutes(10),
                async (sp, ct) =>
                {
                    var ops = sp.GetRequiredService<IPurchaseRequestScheduledOperations>();
                    var reminded = await ops.SendSellerReminderAsync(ct);
                    var expired = await ops.ExpirePendingAsync(ct);
                    if (reminded > 0 || expired > 0)
                    {
                        sp.GetRequiredService<ILogger<ScheduledJobsWorker>>().LogInformation(
                            "PurchaseRequest job: reminders={Reminded}, expired={Expired}",
                            reminded,
                            expired);
                    }
                }),
            new(
                "QuickResponderBadge",
                TimeSpan.FromDays(1),
                (sp, ct) => sp.GetRequiredService<QuickResponderEvaluationService>().EvaluateAsync(ct),
                Offset: TimeSpan.FromHours(2),
                IsOverdueAsync: async (sp, previousRunUtc, ct) =>
                {
                    var lastEvaluatedAt = await sp.GetRequiredService<NeighborGoodsDbContext>()
                        .AspNetUsers
                        .MaxAsync(x => x.QuickResponderEvaluatedAt, ct);
                    return lastEvaluatedAt is null || lastEvaluatedAt < previousRunUtc;
                })
        };

        if (options.ListingExpiryEnabled)
        {
            jobs.Add(new(
                "ListingExpiry",
                TimeSpan.FromHours(1),
                (sp, ct) => sp.GetRequiredService<ListingExpiryJob>().RunOnceAsync(ct)));
        }

        return jobs;
    }
}
