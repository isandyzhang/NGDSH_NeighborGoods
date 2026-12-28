using Microsoft.Extensions.DependencyInjection;
using NeighborGoods.Workers.Line;
using NeighborGoods.Workers.Listings;
using NeighborGoods.Workers.Messaging;
using NeighborGoods.Workers.PurchaseRequests;

namespace NeighborGoods.Workers;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// 註冊背景工作類別（假設 Api 已註冊 DbContext、Email、LINE、SignalR、<see cref="NeighborGoods.Messaging.ISystemMessageRealtimePublisher"/>）。
    /// </summary>
    public static IServiceCollection AddNeighborGoodsWorkerJobs(this IServiceCollection services)
    {
        services.AddScoped<IPurchaseRequestScheduledOperations, PurchaseRequestScheduledOperations>();
        services.AddScoped<QuickResponderEvaluationService>();
        services.AddScoped<UnreadMessageEmailNotificationJob>();
        services.AddScoped<UnreadMessageLineNotificationJob>();
        services.AddScoped<LinePreferencePushJob>();
        services.AddScoped<ListingExpiryJob>();
        services.AddScoped<ILineTransactionGroupService, LineTransactionGroupService>();
        return services;
    }
}
