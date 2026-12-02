using NeighborGoods.Notifications;

namespace NeighborGoods.Api.Tests;

internal sealed class FakeLineMessageSender : ILineMessageSender
{
    public static List<(string ReplyToken, string AltText)> ReplyFlexMessages { get; } = [];
    public static List<(string UserId, string AltText, LinePushContext Context)> PushFlexMessages { get; } = [];

    public Task ReplyFlexAsync(
        string replyToken,
        string altText,
        object flexContents,
        CancellationToken cancellationToken = default)
    {
        ReplyFlexMessages.Add((replyToken, altText));
        return Task.CompletedTask;
    }

    public Task PushFlexAsync(
        string lineUserId,
        string altText,
        object flexContents,
        LinePushContext context,
        CancellationToken cancellationToken = default)
    {
        return TryPushFlexAsync(lineUserId, altText, flexContents, context, cancellationToken);
    }

    public Task<LinePushAttemptResult> TryPushFlexAsync(
        string lineUserId,
        string altText,
        object flexContents,
        LinePushContext context,
        CancellationToken cancellationToken = default,
        int billingUnits = 1)
    {
        _ = billingUnits;
        PushFlexMessages.Add((lineUserId, altText, context));
        return Task.FromResult(LinePushAttemptResult.Ok());
    }

    public Task SendTextAsync(
        string lineUserId,
        string message,
        LinePushContext context,
        CancellationToken cancellationToken = default)
    {
        return PushFlexAsync(lineUserId, message, new { legacy = true, message }, context, cancellationToken);
    }

    public Task SendLinkAsync(
        string lineUserId,
        string message,
        string linkUrl,
        string linkText,
        LinePushContext context,
        CancellationToken cancellationToken = default)
    {
        return PushFlexAsync(
            lineUserId,
            message,
            new { legacy = true, message, linkUrl, linkText },
            context,
            cancellationToken);
    }

    public static void Reset()
    {
        ReplyFlexMessages.Clear();
        PushFlexMessages.Clear();
    }
}
