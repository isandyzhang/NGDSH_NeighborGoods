namespace NeighborGoods.Api.Features.Listing.Contracts;

public sealed record CreateListingResponse(
    Guid Id,
    CreateListingLineGroupShareResult LineGroupShare);

public sealed record CreateListingLineGroupShareResult(
    bool Attempted,
    bool Shared,
    string? Code,
    string? Message);
