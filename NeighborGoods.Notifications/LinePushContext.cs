namespace NeighborGoods.Notifications;

public sealed record LinePushContext(
    string Kind,
    string? UserId = null,
    Guid? ConversationId = null,
    Guid? ListingId = null,
    Guid? RelatedEntityId = null);
