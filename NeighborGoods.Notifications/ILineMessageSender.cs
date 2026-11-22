namespace NeighborGoods.Notifications;

public interface ILineMessageSender
{
    Task ReplyFlexAsync(
        string replyToken,
        string altText,
        object flexContents,
        CancellationToken cancellationToken = default);

    Task PushFlexAsync(
        string lineUserId,
        string altText,
        object flexContents,
        LinePushContext context,
        CancellationToken cancellationToken = default);

    Task<LinePushAttemptResult> TryPushFlexAsync(
        string lineUserId,
        string altText,
        object flexContents,
        LinePushContext context,
        CancellationToken cancellationToken = default,
        int billingUnits = 1);

    Task SendTextAsync(
        string lineUserId,
        string message,
        LinePushContext context,
        CancellationToken cancellationToken = default);

    Task SendLinkAsync(
        string lineUserId,
        string message,
        string linkUrl,
        string linkText,
        LinePushContext context,
        CancellationToken cancellationToken = default);
}
