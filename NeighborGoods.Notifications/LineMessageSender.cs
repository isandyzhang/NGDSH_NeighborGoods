using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NeighborGoods.Data;
using NeighborGoods.Data.Notifications;

namespace NeighborGoods.Notifications;

public sealed class LineMessageSender(
    HttpClient httpClient,
    IOptions<LineMessagingOptions> options,
    LinePushQuotaTracker pushQuotaTracker,
    NeighborGoodsDbContext dbContext,
    ILogger<LineMessageSender> logger) : ILineMessageSender
{
    private const int AltTextMaxLength = 200;
    private const int ProviderResponseMaxLength = 2000;

    private readonly LineMessagingOptions _options = options.Value;

    public async Task ReplyFlexAsync(
        string replyToken,
        string altText,
        object flexContents,
        CancellationToken cancellationToken = default)
    {
        if (!HasAccessTokenConfigured())
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(replyToken))
        {
            logger.LogWarning("LINE reply 略過：replyToken 為空");
            return;
        }

        var payload = new
        {
            replyToken,
            messages =
                new[]
                {
                    new
                    {
                        type = "flex",
                        altText,
                        contents = flexContents
                    }
                }
        };

        _ = await PostPayloadAsync("/message/reply", payload, replyToken, isPush: false, cancellationToken);
    }

    public async Task PushFlexAsync(
        string lineUserId,
        string altText,
        object flexContents,
        LinePushContext context,
        CancellationToken cancellationToken = default)
    {
        _ = await TryPushFlexAsync(lineUserId, altText, flexContents, context, cancellationToken);
    }

    public async Task<LinePushAttemptResult> TryPushFlexAsync(
        string lineUserId,
        string altText,
        object flexContents,
        LinePushContext context,
        CancellationToken cancellationToken = default,
        int billingUnits = 1)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!HasAccessTokenConfigured())
        {
            var missingToken = LinePushAttemptResult.MissingToken();
            await TryWriteAuditAsync(lineUserId, altText, context, missingToken, cancellationToken);
            return missingToken;
        }

        if (string.IsNullOrWhiteSpace(lineUserId))
        {
            logger.LogWarning("LINE push 略過：lineUserId 為空");
            var missingUser = LinePushAttemptResult.MissingLineUserId();
            await TryWriteAuditAsync(lineUserId, altText, context, missingUser, cancellationToken);
            return missingUser;
        }

        var payload = new
        {
            to = lineUserId,
            messages =
                new[]
                {
                    new
                    {
                        type = "flex",
                        altText,
                        contents = flexContents
                    }
                }
        };

        var result = await PostPayloadAsync(
            "/message/push",
            payload,
            lineUserId,
            isPush: true,
            cancellationToken,
            billingUnits);
        await TryWriteAuditAsync(lineUserId, altText, context, result, cancellationToken);
        return result;
    }

    public async Task SendTextAsync(
        string lineUserId,
        string message,
        LinePushContext context,
        CancellationToken cancellationToken = default)
    {
        var flexContents = BuildSimpleFlex(message, null, null);
        await PushFlexAsync(lineUserId, message, flexContents, context, cancellationToken);
    }

    public async Task SendLinkAsync(
        string lineUserId,
        string message,
        string linkUrl,
        string linkText,
        LinePushContext context,
        CancellationToken cancellationToken = default)
    {
        var flexContents = BuildSimpleFlex(message, linkText, linkUrl);
        await PushFlexAsync(lineUserId, message, flexContents, context, cancellationToken);
    }

    private bool HasAccessTokenConfigured()
    {
        if (!string.IsNullOrWhiteSpace(_options.ChannelAccessToken))
        {
            return true;
        }

        logger.LogWarning("LINE 訊息略過：未設定 ChannelAccessToken");
        return false;
    }

    private async Task TryWriteAuditAsync(
        string? lineUserId,
        string altText,
        LinePushContext context,
        LinePushAttemptResult result,
        CancellationToken cancellationToken)
    {
        try
        {
            var log = new LinePushLog
            {
                Id = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow,
                UserId = string.IsNullOrWhiteSpace(context.UserId) ? null : context.UserId,
                LineUserId = lineUserId ?? string.Empty,
                Kind = string.IsNullOrWhiteSpace(context.Kind) ? "Unknown" : context.Kind.Trim(),
                AltText = Truncate(altText, AltTextMaxLength),
                ConversationId = context.ConversationId,
                ListingId = context.ListingId,
                RelatedEntityId = context.RelatedEntityId,
                Success = result.Success,
                ResultCode = result.Code,
                HttpStatusCode = result.HttpStatusCode,
                ProviderResponse = TruncateNullable(result.ProviderResponse, ProviderResponseMaxLength)
            };

            dbContext.LinePushLogs.Add(log);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "LINE push audit 寫入失敗：Kind={Kind}, LineUserId={LineUserId}, Code={Code}",
                context.Kind,
                lineUserId,
                result.Code);
        }
    }

    private async Task<LinePushAttemptResult> PostPayloadAsync(
        string endpoint,
        object payload,
        string targetId,
        bool isPush,
        CancellationToken cancellationToken,
        int billingUnits = 1)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl.TrimEnd('/')}{endpoint}");
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _options.ChannelAccessToken);
            var json = JsonSerializer.Serialize(payload);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning(
                    "LINE 訊息失敗：Status={StatusCode}, Target={TargetId}, Endpoint={Endpoint}, Response={Response}",
                    response.StatusCode,
                    targetId,
                    endpoint,
                    responseContent);
                return LinePushAttemptResult.ProviderFailed((int)response.StatusCode, responseContent);
            }

            if (isPush)
            {
                pushQuotaTracker.Increment(billingUnits);
            }

            return LinePushAttemptResult.Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "LINE 訊息發生例外：Target={TargetId}, Endpoint={Endpoint}", targetId, endpoint);
            return LinePushAttemptResult.Exception(ex.Message);
        }
    }

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }

    private static string? TruncateNullable(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }

    private static object BuildSimpleFlex(string message, string? buttonText, string? buttonUrl)
    {
        if (!string.IsNullOrWhiteSpace(buttonText) && !string.IsNullOrWhiteSpace(buttonUrl))
        {
            return new
            {
                type = "bubble",
                body = new
                {
                    type = "box",
                    layout = "vertical",
                    spacing = "md",
                    contents = new object[]
                    {
                        new
                        {
                            type = "text",
                            text = "NeighborGoods",
                            weight = "bold",
                            size = "lg"
                        },
                        new
                        {
                            type = "text",
                            text = message,
                            wrap = true,
                            size = "md"
                        }
                    }
                },
                footer = new
                {
                    type = "box",
                    layout = "vertical",
                    contents = new object[]
                    {
                        new
                        {
                            type = "button",
                            style = "primary",
                            action = new
                            {
                                type = "uri",
                                label = buttonText,
                                uri = buttonUrl
                            }
                        }
                    }
                }
            };
        }

        return new
        {
            type = "bubble",
            body = new
            {
                type = "box",
                layout = "vertical",
                spacing = "md",
                contents = new object[]
                {
                    new
                    {
                        type = "text",
                        text = "NeighborGoods",
                        weight = "bold",
                        size = "lg"
                    },
                    new
                    {
                        type = "text",
                        text = message,
                        wrap = true,
                        size = "md"
                    }
                }
            }
        };
    }
}
