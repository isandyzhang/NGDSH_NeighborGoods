namespace NeighborGoods.Api.Features.Admin.Contracts.Responses;

public sealed record AdminLinePushLogItemResponse(
    Guid Id,
    DateTime CreatedAt,
    string Kind,
    string? UserId,
    string? DisplayName,
    string LineUserId,
    string AltText,
    bool Success,
    string ResultCode,
    int? HttpStatusCode,
    string? ProviderResponse,
    Guid? ConversationId,
    Guid? ListingId,
    Guid? RelatedEntityId);

public sealed record AdminLinePushLogListResponse(
    IReadOnlyList<AdminLinePushLogItemResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    int SuccessCount);
