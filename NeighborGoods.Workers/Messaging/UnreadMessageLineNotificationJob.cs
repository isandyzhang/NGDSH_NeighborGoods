using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NeighborGoods.Data;
using NeighborGoods.Notifications;
using NeighborGoods.Workers.Listings;

namespace NeighborGoods.Workers.Messaging;

public sealed class UnreadMessageLineNotificationJob(
    NeighborGoodsDbContext dbContext,
    ILineMessageSender lineMessageSender,
    LineFlexMessageBuilder flexMessageBuilder,
    ListingImagePublicUrlResolver listingImagePublicUrlResolver,
    ILogger<UnreadMessageLineNotificationJob> logger)
{
    private const int UnreadDelayMinutes = 5;

    public async Task RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var thresholdTime = now.AddMinutes(-UnreadDelayMinutes);

        var targets = await UnreadMessageNotificationQuery.GetTargetsAsync(
            dbContext,
            UnreadNotificationChannel.Line,
            thresholdTime,
            cancellationToken);

        if (targets.Count == 0)
        {
            return;
        }

        var userIds = targets.Select(x => x.UserId).ToList();
        var users = await dbContext.AspNetUsers
            .Where(x => userIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        var listingIds = targets.Select(x => x.ListingId).Distinct().ToList();

        var listingTitles = await dbContext.Listings
            .AsNoTracking()
            .Where(x => listingIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Title })
            .ToDictionaryAsync(x => x.Id, x => x.Title, cancellationToken);

        var coverImages = await GetCoverImageMapAsync(listingIds, cancellationToken);

        var successCount = 0;
        foreach (var (userId, conversationId, listingId) in targets)
        {
            if (!users.TryGetValue(userId, out var user) || string.IsNullOrEmpty(user.LineMessagingApiUserId))
            {
                continue;
            }

            try
            {
                var listingTitle = listingTitles.TryGetValue(listingId, out var title)
                    ? title
                    : "未命名商品";
                var imageUrl = listingImagePublicUrlResolver.Resolve(
                    coverImages.GetValueOrDefault(listingId));

                var card = flexMessageBuilder.BuildUnreadMessageCard(
                    new LineUnreadMessageItem(conversationId, listingTitle, imageUrl));

                await lineMessageSender.PushFlexAsync(
                    user.LineMessagingApiUserId,
                    card.AltText,
                    card.Contents,
                    new LinePushContext(
                        LinePushKinds.Unread,
                        UserId: userId,
                        ConversationId: conversationId,
                        ListingId: listingId),
                    cancellationToken);

                user.LineUnreadNotificationLastSentAt = now;
                successCount++;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Failed to send unread message LINE notification. UserId={UserId}",
                    userId);
            }
        }

        if (successCount > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<Dictionary<Guid, string?>> GetCoverImageMapAsync(
        IReadOnlyCollection<Guid> listingIds,
        CancellationToken cancellationToken)
    {
        if (listingIds.Count == 0)
        {
            return [];
        }

        var rows = await dbContext.ListingImages
            .AsNoTracking()
            .Where(x => listingIds.Contains(x.ListingId))
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.CreatedAt)
            .Select(x => new { x.ListingId, x.ImageUrl })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => x.ListingId)
            .ToDictionary(g => g.Key, g => (string?)g.First().ImageUrl);
    }
}
