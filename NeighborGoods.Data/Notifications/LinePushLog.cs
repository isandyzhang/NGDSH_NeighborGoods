namespace NeighborGoods.Data.Notifications;

public sealed class LinePushLog
{
    public Guid Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? UserId { get; set; }

    public string LineUserId { get; set; } = string.Empty;

    /// <summary>Unread | Preference | PurchaseReminder | ListingExpiry | Binding | AdminTest</summary>
    public string Kind { get; set; } = string.Empty;

    public string AltText { get; set; } = string.Empty;

    public Guid? ConversationId { get; set; }

    public Guid? ListingId { get; set; }

    public Guid? RelatedEntityId { get; set; }

    public bool Success { get; set; }

    public string ResultCode { get; set; } = string.Empty;

    public int? HttpStatusCode { get; set; }

    public string? ProviderResponse { get; set; }
}
