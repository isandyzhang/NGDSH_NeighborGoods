using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NeighborGoods.Data;
using NeighborGoods.Notifications;

namespace NeighborGoods.Workers.Messaging;

public sealed class UnreadMessageEmailNotificationJob(
    NeighborGoodsDbContext dbContext,
    IEmailSender emailSender,
    IOptions<LineMessagingOptions> lineMessagingOptions,
    ILogger<UnreadMessageEmailNotificationJob> logger)
{
    private const int UnreadDelayMinutes = 5;
    private const string DefaultWebBaseUrl = "https://www.neighborgoodstw.com";

    private readonly string _webBaseUrl = string.IsNullOrWhiteSpace(lineMessagingOptions.Value.WebBaseUrl)
        ? DefaultWebBaseUrl
        : lineMessagingOptions.Value.WebBaseUrl.TrimEnd('/');

    public async Task RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var thresholdTime = now.AddMinutes(-UnreadDelayMinutes);

        var targets = await UnreadMessageNotificationQuery.GetTargetsAsync(
            dbContext,
            UnreadNotificationChannel.Email,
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

        var successCount = 0;
        foreach (var (userId, conversationId, _) in targets)
        {
            if (!users.TryGetValue(userId, out var user) || string.IsNullOrEmpty(user.Email))
            {
                continue;
            }

            try
            {
                var chatUrl = $"{_webBaseUrl}/messages/{conversationId}";
                await emailSender.SendAsync(
                    user.Email,
                    "你有未讀訊息",
                    $"你有尚未讀取的新訊息。\n\n請點擊此連結查看：{chatUrl}",
                    cancellationToken: cancellationToken);

                user.EmailNotificationLastSentAt = now;
                successCount++;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send unread message email notification. UserId={UserId}", userId);
            }
        }

        if (successCount > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
