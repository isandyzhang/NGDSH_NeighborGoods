using Microsoft.EntityFrameworkCore;
using NeighborGoods.Data;

namespace NeighborGoods.Workers.Messaging;

internal enum UnreadNotificationChannel
{
    Email,
    Line
}

internal sealed record UnreadNotificationTarget(string UserId, Guid ConversationId, Guid ListingId);

internal static class UnreadMessageNotificationQuery
{
    /// <summary>
    /// 在資料庫端篩出尚未讀取、也尚未通知過的訊息，每位收件人只回傳一筆。
    /// </summary>
    public static async Task<IReadOnlyList<UnreadNotificationTarget>> GetTargetsAsync(
        NeighborGoodsDbContext dbContext,
        UnreadNotificationChannel channel,
        DateTime thresholdTime,
        CancellationToken cancellationToken)
    {
        var isEmail = channel == UnreadNotificationChannel.Email;

        var candidates = dbContext.Messages
            .AsNoTracking()
            .Where(m => m.CreatedAt <= thresholdTime)
            .Select(m => new
            {
                m.ConversationId,
                m.Conversation.ListingId,
                m.SenderId,
                m.CreatedAt,
                RecipientId = m.Conversation.Participant1Id != m.SenderId
                    ? m.Conversation.Participant1Id
                    : m.Conversation.Participant2Id,
                LastReadAt = m.Conversation.Participant1Id != m.SenderId
                    ? m.Conversation.Participant1LastReadAt
                    : m.Conversation.Participant2LastReadAt
            })
            .Where(m => m.RecipientId != m.SenderId)
            .Where(m => m.LastReadAt == null || m.CreatedAt > m.LastReadAt);

        var recipients = dbContext.AspNetUsers.AsNoTracking();
        recipients = isEmail
            ? recipients.Where(u => u.EmailNotificationEnabled && u.EmailConfirmed && u.Email != null && u.Email != string.Empty)
            : recipients.Where(u =>
                u.LineMessagingApiUserId != null &&
                u.LineMessagingApiUserId != string.Empty &&
                u.LineMessagingApiAuthorizedAt != null);

        var rows = await (
                from m in candidates
                join u in recipients on m.RecipientId equals u.Id
                let lastSentAt = isEmail ? u.EmailNotificationLastSentAt : u.LineUnreadNotificationLastSentAt
                where lastSentAt == null || m.CreatedAt > lastSentAt
                group m by new { m.RecipientId, m.ConversationId, m.ListingId } into g
                select new
                {
                    g.Key.RecipientId,
                    g.Key.ConversationId,
                    g.Key.ListingId,
                    FirstUnreadAt = g.Min(x => x.CreatedAt)
                })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => x.RecipientId)
            .Select(g => g.OrderBy(x => x.FirstUnreadAt).First())
            .Select(x => new UnreadNotificationTarget(x.RecipientId, x.ConversationId, x.ListingId))
            .ToList();
    }
}
