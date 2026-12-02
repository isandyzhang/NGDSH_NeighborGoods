using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NeighborGoods.Api.Features.Admin.Contracts.Requests;
using NeighborGoods.Api.Features.Admin.Contracts.Responses;
using NeighborGoods.Api.Features.Admin.Services;
using NeighborGoods.Api.Features.Announcements.Contracts;
using NeighborGoods.Api.Features.Announcements.Services;
using NeighborGoods.Api.Features.Listing;
using NeighborGoods.Api.Features.Listing.Contracts;
using NeighborGoods.Api.Features.Messaging;
using NeighborGoods.Api.Features.Messaging.Contracts.Responses;
using NeighborGoods.Api.Features.Surveys;
using NeighborGoods.Api.Features.Surveys.Contracts;
using NeighborGoods.Api.Infrastructure.Storage;
using NeighborGoods.Api.Shared.ApiContracts;
using NeighborGoods.Api.Shared.Security;
using NeighborGoods.Data;
using NeighborGoods.Data.Announcements;
using NeighborGoods.Data.Line;
using NeighborGoods.Data.PurchaseRequests;
using NeighborGoods.Notifications;
using NeighborGoods.Workers.Line;

namespace NeighborGoods.Api.Features.Admin;

public static class AdminEndpoints
{
    private const int AdminRoleCode = 3;
    private const int TopSubmissionPendingCode = 0;
    private const string AdminMessageDisplayName = "管理員";

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/admin/dashboard", GetAdminDashboardAsync)
        .WithName("GetAdminDashboardV1")
        .RequireAuthorization();

        app.MapPatch("/api/v1/admin/listings/{id:guid}/force-status", ForceListingStatusAsync)
        .WithName("AdminForceListingStatusV1")
        .RequireAuthorization();

        app.MapPatch("/api/v1/admin/listings/batch-status", BatchForceListingStatusAsync)
        .WithName("AdminBatchForceListingStatusV1")
        .RequireAuthorization();

        app.MapDelete("/api/v1/admin/listings/{id:guid}/hard-delete", HardDeleteListingAsync)
        .WithName("AdminHardDeleteListingV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/listings", GetAdminListingsAsync)
        .WithName("AdminGetListingsV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/listings/{id:guid}", GetAdminListingDetailAsync)
        .WithName("AdminGetListingDetailV1")
        .RequireAuthorization();

        app.MapPatch("/api/v1/admin/listings/{id:guid}", UpdateAdminListingAsync)
        .WithName("AdminUpdateListingV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/listings/{id:guid}/purchase-requests", GetAdminListingPurchaseRequestsAsync)
        .WithName("AdminGetListingPurchaseRequestsV1")
        .RequireAuthorization();

        app.MapPatch("/api/v1/admin/purchase-requests/{requestId:guid}/status", UpdateAdminPurchaseRequestStatusAsync)
        .WithName("AdminUpdatePurchaseRequestStatusV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/members", GetAdminMembersAsync)
        .WithName("AdminGetMembersV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/announcements", GetAdminAnnouncementsAsync)
        .WithName("AdminGetAnnouncementsV1")
        .RequireAuthorization();

        app.MapPost("/api/v1/admin/announcements", CreateAdminAnnouncementAsync)
        .WithName("AdminCreateAnnouncementV1")
        .RequireAuthorization();

        app.MapPatch("/api/v1/admin/announcements/{id:guid}", UpdateAdminAnnouncementAsync)
        .WithName("AdminUpdateAnnouncementV1")
        .RequireAuthorization();

        app.MapPatch("/api/v1/admin/announcements/{id:guid}/enabled", SetAdminAnnouncementEnabledAsync)
        .WithName("AdminSetAnnouncementEnabledV1")
        .RequireAuthorization();

        app.MapDelete("/api/v1/admin/announcements/{id:guid}", DeleteAdminAnnouncementAsync)
        .WithName("AdminDeleteAnnouncementV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/conversations", GetAdminConversationsAsync)
        .WithName("AdminGetConversationsV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/conversations/by-listing", GetAdminConversationsByListingAsync)
        .WithName("AdminGetConversationsByListingV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/conversations/{conversationId:guid}/messages", GetAdminConversationMessagesAsync)
        .WithName("AdminGetConversationMessagesV1")
        .RequireAuthorization();

        app.MapPost("/api/v1/admin/conversations/{conversationId:guid}/messages", PostAdminConversationMessageAsync)
        .WithName("AdminPostConversationMessageV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/surveys", GetAdminSurveysAsync)
        .WithName("AdminGetSurveysV1")
        .RequireAuthorization();

        app.MapPost("/api/v1/admin/line/test-push", SendAdminLineTestPushAsync)
        .WithName("AdminSendLineTestPushV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/line/transaction-group", GetAdminLineTransactionGroupAsync)
        .WithName("AdminGetLineTransactionGroupV1")
        .RequireAuthorization();

        app.MapPost("/api/v1/admin/line/transaction-group/{id:guid}/activate", ActivateAdminLineTransactionGroupAsync)
        .WithName("AdminActivateLineTransactionGroupV1")
        .RequireAuthorization();

        app.MapGet("/api/v1/admin/line/push-logs", GetAdminLinePushLogsAsync)
        .WithName("AdminGetLinePushLogsV1")
        .RequireAuthorization();

        return app;
    }

    private static async Task<IResult> GetAdminLineTransactionGroupAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        ILineTransactionGroupService lineTransactionGroupService,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var snapshot = await lineTransactionGroupService.GetSnapshotAsync(ct);
        return Results.Ok(ApiResponseFactory.Success(ToGroupResponse(snapshot), httpContext));
    }

    private static async Task<IResult> ActivateAdminLineTransactionGroupAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        ILineTransactionGroupService lineTransactionGroupService,
        Guid id,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var ok = await lineTransactionGroupService.ActivateAsync(id, ct);
        if (!ok)
        {
            return Results.NotFound(ApiResponseFactory.Error(
                "LINE_TRANSACTION_GROUP_NOT_FOUND",
                "找不到此 LINE 群組紀錄",
                httpContext));
        }

        var snapshot = await lineTransactionGroupService.GetSnapshotAsync(ct);
        return Results.Ok(ApiResponseFactory.Success(ToGroupResponse(snapshot), httpContext));
    }

    private static AdminLineTransactionGroupResponse ToGroupResponse(LineTransactionGroupSnapshot snapshot) =>
        new(
            snapshot.Active is null ? null : ToGroupItem(snapshot.Active),
            snapshot.Inactive.Select(ToGroupItem).ToList());

    private static AdminLineTransactionGroupItemResponse ToGroupItem(LineTransactionGroup entity) =>
        new(
            entity.Id,
            entity.GroupId,
            entity.IsActive,
            entity.JoinedAt,
            entity.LeftAt);

    private static async Task<IResult> GetAdminDashboardAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var totalListings = await dbContext.Listings.AsNoTracking().CountAsync(ct);
        var now = DateTime.UtcNow;
        var sevenDaysAgo = now.AddDays(-7);
        var activeListings = await dbContext.Listings.AsNoTracking().CountAsync(x => x.Status == (int)ListingStatus.Active, ct);
        var soldListings = await dbContext.Listings.AsNoTracking().CountAsync(x => x.Status == (int)ListingStatus.Sold, ct);
        var donatedListings = await dbContext.Listings.AsNoTracking().CountAsync(x => x.Status == (int)ListingStatus.Donated, ct);
        var givenOrTradedListings = await dbContext.Listings.AsNoTracking().CountAsync(x => x.Status == (int)ListingStatus.GivenOrTraded, ct);
        var activeListingsLast7Days = await dbContext.Listings.AsNoTracking()
            .CountAsync(x => x.Status == (int)ListingStatus.Active && x.CreatedAt >= sevenDaysAgo, ct);
        var soldListingsLast7Days = await dbContext.Listings.AsNoTracking()
            .CountAsync(x => x.Status == (int)ListingStatus.Sold && x.UpdatedAt >= sevenDaysAgo, ct);
        var donatedListingsLast7Days = await dbContext.Listings.AsNoTracking()
            .CountAsync(x => x.Status == (int)ListingStatus.Donated && x.UpdatedAt >= sevenDaysAgo, ct);
        var givenOrTradedListingsLast7Days = await dbContext.Listings.AsNoTracking()
            .CountAsync(x => x.Status == (int)ListingStatus.GivenOrTraded && x.UpdatedAt >= sevenDaysAgo, ct);

        var totalMembers = await dbContext.AspNetUsers.AsNoTracking().CountAsync(ct);
        var passwordLoginMembers = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.PasswordHash != null && x.PasswordHash != "", ct);
        var lineLoginMembers = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.LineUserId != null && x.LineUserId != "", ct);
        var emailBoundMembers = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.EmailConfirmed, ct);
        var lineOfficialBoundMembers = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.LineMessagingApiAuthorizedAt != null, ct);

        var oneDayAgo = now.AddDays(-1);
        var thirtyDaysAgo = now.AddDays(-30);
        var activeMembers24h = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.LastLoginAt != null && x.LastLoginAt >= oneDayAgo, ct);
        var activeMembers7d = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.LastLoginAt != null && x.LastLoginAt >= sevenDaysAgo, ct);
        var activeMembers30d = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.LastLoginAt != null && x.LastLoginAt >= thirtyDaysAgo, ct);
        var emailedMembers24h = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.EmailNotificationLastSentAt != null && x.EmailNotificationLastSentAt >= oneDayAgo, ct);
        var emailedMembers7d = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.EmailNotificationLastSentAt != null && x.EmailNotificationLastSentAt >= sevenDaysAgo, ct);
        var emailedMembers30d = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.EmailNotificationLastSentAt != null && x.EmailNotificationLastSentAt >= thirtyDaysAgo, ct);
        var lineNotifiedMembers24h = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.LineNotificationLastSentAt != null && x.LineNotificationLastSentAt >= oneDayAgo, ct);
        var lineNotifiedMembers7d = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.LineNotificationLastSentAt != null && x.LineNotificationLastSentAt >= sevenDaysAgo, ct);
        var lineNotifiedMembers30d = await dbContext.AspNetUsers.AsNoTracking().CountAsync(x => x.LineNotificationLastSentAt != null && x.LineNotificationLastSentAt >= thirtyDaysAgo, ct);
        var pendingTopSubmissions = await dbContext.ListingTopSubmissions.AsNoTracking().CountAsync(x => x.Status == TopSubmissionPendingCode, ct);
        var unreadAdminMessages = await dbContext.AdminMessages.AsNoTracking().CountAsync(x => !x.IsRead, ct);

        var latestListings = await dbContext.Listings
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(5)
            .Select(x => new AdminDashboardListingResponse(x.Id, x.Title, x.Seller.DisplayName, x.Price, x.IsFree, x.Status, x.IsPinned, x.CreatedAt))
            .ToListAsync(ct);
        var latestMessages = await dbContext.AdminMessages
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(5)
            .Select(x => new AdminDashboardMessageResponse(x.Id, x.Sender.DisplayName, x.Content, x.IsRead, x.CreatedAt))
            .ToListAsync(ct);
        var latestTopSubmissions = await dbContext.ListingTopSubmissions
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(5)
            .Select(x => new AdminDashboardTopSubmissionResponse(x.Id, x.User.DisplayName, x.ListingId, x.FeedbackTitle, x.Status, x.CreatedAt))
            .ToListAsync(ct);

        var payload = new AdminDashboardResponse(
            new AdminDashboardKpiResponse(
                totalListings,
                activeListings,
                soldListings,
                donatedListings,
                givenOrTradedListings,
                activeListingsLast7Days,
                soldListingsLast7Days,
                donatedListingsLast7Days,
                givenOrTradedListingsLast7Days,
                totalMembers,
                passwordLoginMembers,
                lineLoginMembers,
                emailBoundMembers,
                lineOfficialBoundMembers,
                activeMembers24h,
                activeMembers7d,
                activeMembers30d,
                emailedMembers24h,
                emailedMembers7d,
                emailedMembers30d,
                lineNotifiedMembers24h,
                lineNotifiedMembers7d,
                lineNotifiedMembers30d,
                pendingTopSubmissions,
                unreadAdminMessages),
            latestListings,
            latestMessages,
            latestTopSubmissions);

        return Results.Ok(ApiResponseFactory.Success(payload, httpContext));
    }

    private static async Task<IResult> ForceListingStatusAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        Guid id,
        AdminForceListingStatusRequest request,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        if (!Enum.IsDefined(typeof(ListingStatus), request.Status))
        {
            return Results.BadRequest(ApiResponseFactory.Error("VALIDATION_ERROR", "無效的商品狀態代碼", httpContext));
        }

        var listing = await dbContext.Listings.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (listing is null)
        {
            return Results.NotFound(ApiResponseFactory.Error("LISTING_NOT_FOUND", "找不到商品", httpContext));
        }

        listing.Status = request.Status;
        listing.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(ct);

        return Results.Ok(ApiResponseFactory.Success(new { id, status = listing.Status, forced = true }, httpContext));
    }

    private static async Task<IResult> HardDeleteListingAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        IBlobStorage blobStorage,
        Guid id,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var listingExists = await dbContext.Listings.AsNoTracking().AnyAsync(x => x.Id == id, ct);
        if (!listingExists)
        {
            return Results.NotFound(ApiResponseFactory.Error("LISTING_NOT_FOUND", "找不到商品", httpContext));
        }

        var imageBlobNames = await dbContext.ListingImages.Where(x => x.ListingId == id).Select(x => x.ImageUrl).ToListAsync(ct);
        var conversationIds = await dbContext.Conversations.Where(x => x.ListingId == id).Select(x => x.Id).ToListAsync(ct);

        await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
        await dbContext.Reviews.Where(x => x.ListingId == id).ExecuteDeleteAsync(ct);
        await dbContext.PurchaseRequests.Where(x => x.ListingId == id).ExecuteDeleteAsync(ct);
        if (conversationIds.Count > 0)
        {
            await dbContext.Messages.Where(x => conversationIds.Contains(x.ConversationId)).ExecuteDeleteAsync(ct);
            await dbContext.Conversations.Where(x => conversationIds.Contains(x.Id)).ExecuteDeleteAsync(ct);
        }

        await dbContext.ListingFavorites.Where(x => x.ListingId == id).ExecuteDeleteAsync(ct);
        await dbContext.ListingTopSubmissions.Where(x => x.ListingId == id).ExecuteDeleteAsync(ct);
        await dbContext.ListingImages.Where(x => x.ListingId == id).ExecuteDeleteAsync(ct);
        await dbContext.Listings.Where(x => x.Id == id).ExecuteDeleteAsync(ct);
        await tx.CommitAsync(ct);

        foreach (var rawUrl in imageBlobNames)
        {
            var blobName = ListingBlobPath.ToBlobNameForDeletion(rawUrl);
            if (string.IsNullOrWhiteSpace(blobName))
            {
                continue;
            }

            try
            {
                await blobStorage.DeleteAsync(blobName, ct);
            }
            catch
            {
                // hard delete 以 DB 移除為主，blob 清理失敗不阻擋主流程
            }
        }

        return Results.Ok(ApiResponseFactory.Success(new { id, deleted = true, hardDeleted = true }, httpContext));
    }

    private static async Task<IResult> BatchForceListingStatusAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        AdminBatchListingStatusRequest request,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        if (!Enum.IsDefined(typeof(ListingStatus), request.Status))
        {
            return Results.BadRequest(ApiResponseFactory.Error("VALIDATION_ERROR", "無效的商品狀態代碼", httpContext));
        }

        var ids = request.ListingIds
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return Results.BadRequest(ApiResponseFactory.Error("VALIDATION_ERROR", "請提供至少一筆商品 ID", httpContext));
        }

        var count = await dbContext.Listings
            .Where(x => ids.Contains(x.Id))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, request.Status)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), ct);

        return Results.Ok(ApiResponseFactory.Success(new { updatedCount = count, status = request.Status }, httpContext));
    }

    private static async Task<IResult> GetAdminListingsAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        string? q = null,
        int? status = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var normalizedPage = Math.Max(page, 1);
        var normalizedPageSize = Math.Clamp(pageSize, 1, 100);
        var query = dbContext.Listings.AsNoTracking().AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var keyword = q.Trim();
            query = query.Where(x =>
                EF.Functions.Like(x.Title, $"%{keyword}%") ||
                (x.Description != null && EF.Functions.Like(x.Description, $"%{keyword}%")) ||
                EF.Functions.Like(x.Seller.DisplayName, $"%{keyword}%"));
        }

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .Select(x => new AdminListingManagementItemResponse(
                x.Id,
                x.Title,
                x.Seller.DisplayName,
                Convert.ToInt32(x.Price),
                x.IsFree,
                x.Status,
                x.IsPinned,
                x.PurchaseRequests.Count,
                x.CreatedAt))
            .ToListAsync(ct);

        var payload = new AdminListingManagementResponse(
            items,
            new AdminListingManagementPaginationResponse(
                normalizedPage,
                normalizedPageSize,
                totalCount,
                (int)Math.Ceiling(totalCount / (double)normalizedPageSize)));

        return Results.Ok(ApiResponseFactory.Success(payload, httpContext));
    }

    private static async Task<IResult> GetAdminListingPurchaseRequestsAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        Guid id,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "Admin access is required.", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        if (!await dbContext.Listings.AsNoTracking().AnyAsync(x => x.Id == id, ct))
        {
            return Results.NotFound(ApiResponseFactory.Error("LISTING_NOT_FOUND", "Listing was not found.", httpContext));
        }

        var rows = await dbContext.PurchaseRequests
            .AsNoTracking()
            .Where(x => x.ListingId == id)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.ListingId,
                x.ConversationId,
                x.BuyerId,
                BuyerDisplayName = x.Buyer.DisplayName,
                x.SellerId,
                SellerDisplayName = x.Seller.DisplayName,
                x.Status,
                x.CreatedAt,
                x.ExpireAt,
                x.RespondedAt,
                x.ResponseReason
            })
            .ToListAsync(ct);

        var currentId = rows.FirstOrDefault()?.Id;
        var items = rows.Select(x => new AdminPurchaseRequestResponse(
            x.Id,
            x.ListingId,
            x.ConversationId,
            x.BuyerId,
            x.BuyerDisplayName,
            x.SellerId,
            x.SellerDisplayName,
            x.Status,
            x.CreatedAt,
            x.ExpireAt,
            x.RespondedAt,
            x.ResponseReason,
            x.Id == currentId)).ToList();

        return Results.Ok(ApiResponseFactory.Success(
            new AdminListingPurchaseRequestsResponse(id, items),
            httpContext));
    }

    private static async Task<IResult> UpdateAdminPurchaseRequestStatusAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        Guid requestId,
        AdminUpdatePurchaseRequestStatusRequest request,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "Admin access is required.", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        if (!Enum.IsDefined(typeof(PurchaseRequestStatus), request.Status))
        {
            return Results.BadRequest(ApiResponseFactory.Error(
                "VALIDATION_ERROR",
                "Invalid purchase request status.",
                httpContext));
        }

        var entity = await dbContext.PurchaseRequests
            .Include(x => x.Listing)
            .FirstOrDefaultAsync(x => x.Id == requestId, ct);
        if (entity is null)
        {
            return Results.NotFound(ApiResponseFactory.Error(
                "PURCHASE_REQUEST_NOT_FOUND",
                "Purchase request was not found.",
                httpContext));
        }

        var latestRequestId = await dbContext.PurchaseRequests
            .Where(x => x.ListingId == entity.ListingId)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Select(x => x.Id)
            .FirstAsync(ct);

        if (entity.Id != latestRequestId)
        {
            return Results.Json(
                ApiResponseFactory.Error(
                    "PURCHASE_REQUEST_NOT_CURRENT",
                    "Only the latest transaction record can be adjusted.",
                    httpContext),
                statusCode: StatusCodes.Status409Conflict);
        }

        var now = DateTime.UtcNow;
        var targetStatus = (PurchaseRequestStatus)request.Status;
        entity.Status = request.Status;
        entity.RespondedAt = targetStatus == PurchaseRequestStatus.Pending ? null : now;
        entity.ResponseReason = targetStatus == PurchaseRequestStatus.Pending
            ? null
            : string.IsNullOrWhiteSpace(request.Reason)
                ? "Admin adjusted the transaction status."
                : request.Reason.Trim();

        entity.Listing.Status = targetStatus switch
        {
            PurchaseRequestStatus.Accepted => (int)ListingStatus.Reserved,
            PurchaseRequestStatus.SellerMarkedCompleted or PurchaseRequestStatus.Completed =>
                (int)ResolveCompletedListingStatus(entity.Listing),
            _ => (int)ListingStatus.Active
        };
        entity.Listing.BuyerId = targetStatus is PurchaseRequestStatus.SellerMarkedCompleted or PurchaseRequestStatus.Completed
            ? entity.BuyerId
            : null;
        entity.Listing.UpdatedAt = now;

        await dbContext.SaveChangesAsync(ct);

        return Results.Ok(ApiResponseFactory.Success(new
        {
            id = entity.Id,
            status = entity.Status,
            listingId = entity.ListingId,
            listingStatus = entity.Listing.Status,
            isCurrent = entity.Id == latestRequestId
        }, httpContext));
    }

    private static async Task<IResult> GetAdminListingDetailAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        Guid id,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext), statusCode: StatusCodes.Status403Forbidden);
        }

        var item = await dbContext.Listings
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new AdminListingDetailResponse(
                x.Id,
                x.Title,
                x.Description,
                x.Category,
                x.Condition,
                Convert.ToInt32(x.Price),
                x.Residence,
                x.PickupLocationText != "" ? x.PickupLocationText : "私訊",
                x.IsFree,
                x.IsCharity,
                x.IsTradeable,
                x.Status,
                x.SellerId,
                x.Seller.DisplayName,
                x.ListingImages
                    .OrderBy(img => img.SortOrder)
                    .Select(img => new AdminListingImageResponse(img.Id, img.ImageUrl, img.SortOrder))
                    .ToList()))
            .FirstOrDefaultAsync(ct);

        if (item is null)
        {
            return Results.NotFound(ApiResponseFactory.Error("LISTING_NOT_FOUND", "找不到商品", httpContext));
        }

        return Results.Ok(ApiResponseFactory.Success(item, httpContext));
    }

    private static async Task<IResult> UpdateAdminListingAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        Guid id,
        AdminUpdateListingRequest request,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext), statusCode: StatusCodes.Status403Forbidden);
        }

        if (!Enum.IsDefined(typeof(ListingStatus), request.Status))
        {
            return Results.BadRequest(ApiResponseFactory.Error("VALIDATION_ERROR", "無效的商品狀態代碼", httpContext));
        }

        var listing = await dbContext.Listings.Include(x => x.ListingImages).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (listing is null)
        {
            return Results.NotFound(ApiResponseFactory.Error("LISTING_NOT_FOUND", "找不到商品", httpContext));
        }

        var pickupLocationText = request.PickupLocation?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(pickupLocationText))
        {
            return Results.BadRequest(ApiResponseFactory.Error("VALIDATION_ERROR", "請填寫面交地點", httpContext));
        }

        if (pickupLocationText.Length > ListingConstants.MaxPickupLocationLength)
        {
            return Results.BadRequest(ApiResponseFactory.Error(
                "VALIDATION_ERROR",
                $"面交地點不可超過 {ListingConstants.MaxPickupLocationLength} 字",
                httpContext));
        }

        listing.Title = request.Title.Trim();
        listing.Description = request.Description?.Trim() ?? string.Empty;
        listing.Category = request.CategoryCode;
        listing.Condition = request.ConditionCode;
        listing.Price = request.IsFree ? 0 : Math.Max(request.Price, 0);
        listing.Residence = request.ResidenceCode;
        listing.PickupLocationText = pickupLocationText;
        listing.PickupLocation = ListingConstants.LegacyDefaultPickupLocationCode;
        listing.IsFree = request.IsFree || request.Price == 0;
        listing.IsCharity = request.IsCharity;
        listing.IsTradeable = request.IsTradeable;
        listing.Status = request.Status;
        listing.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(ct);
        return Results.Ok(ApiResponseFactory.Success(new { id, updated = true, status = listing.Status }, httpContext));
    }

    private static async Task<IResult> GetAdminMembersAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        string? q = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext), statusCode: StatusCodes.Status403Forbidden);
        }

        var normalizedPage = Math.Max(page, 1);
        var normalizedPageSize = Math.Clamp(pageSize, 1, 100);
        var query = dbContext.AspNetUsers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var keyword = q.Trim();
            query = query.Where(x =>
                EF.Functions.Like(x.DisplayName, $"%{keyword}%") ||
                (x.Email != null && EF.Functions.Like(x.Email, $"%{keyword}%")) ||
                (x.UserName != null && EF.Functions.Like(x.UserName, $"%{keyword}%")));
        }

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .Select(x => new AdminMemberListItemResponse(
                x.Id,
                x.DisplayName,
                x.UserName,
                x.Email,
                x.EmailConfirmed,
                x.LineUserId,
                x.LineContactId,
                x.Role,
                x.CreatedAt,
                x.LastLoginAt,
                x.LineMessagingApiAuthorizedAt,
                x.LineNotificationPreference,
                x.TopPinCredits,
                x.IsQuickResponder,
                x.PhoneNumber,
                x.LockoutEnabled,
                !string.IsNullOrWhiteSpace(x.PasswordHash)))
            .ToListAsync(ct);

        var payload = new AdminMemberListResponse(
            items,
            normalizedPage,
            normalizedPageSize,
            totalCount,
            (int)Math.Ceiling(totalCount / (double)normalizedPageSize));
        return Results.Ok(ApiResponseFactory.Success(payload, httpContext));
    }

    private static async Task<IResult> GetAdminAnnouncementsAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        AnnouncementQueryService queryService,
        NeighborGoodsDbContext dbContext,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var items = await queryService.GetAllForAdminAsync(ct);
        return Results.Ok(ApiResponseFactory.Success(new AdminAnnouncementsListResponse(items), httpContext));
    }

    private static async Task<IResult> CreateAdminAnnouncementAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        UpsertAnnouncementRequest request,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var validation = AnnouncementValidation.ValidateWrite(
            request.Message,
            request.Severity,
            request.Scope,
            request.StartsAt,
            request.EndsAt,
            request.LinkUrl);
        if (!validation.IsValid)
        {
            return Results.BadRequest(ApiResponseFactory.Error(validation.ErrorCode!, validation.ErrorMessage!, httpContext));
        }

        var userId = currentUser.GetRequiredUserId();
        var now = DateTime.UtcNow;
        var entity = new SiteAnnouncement
        {
            Id = Guid.NewGuid(),
            Message = request.Message.Trim(),
            Severity = request.Severity,
            Scope = request.Scope,
            SortOrder = request.SortOrder,
            IsEnabled = request.IsEnabled,
            StartsAt = request.StartsAt,
            EndsAt = request.EndsAt,
            LinkUrl = string.IsNullOrWhiteSpace(request.LinkUrl) ? null : request.LinkUrl.Trim(),
            LinkLabel = string.IsNullOrWhiteSpace(request.LinkLabel) ? null : request.LinkLabel.Trim(),
            CreatedAt = now,
            CreatedByUserId = userId,
        };

        dbContext.SiteAnnouncements.Add(entity);
        await dbContext.SaveChangesAsync(ct);

        return Results.Ok(ApiResponseFactory.Success(ToAdminResponse(entity), httpContext));
    }

    private static async Task<IResult> UpdateAdminAnnouncementAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        Guid id,
        UpsertAnnouncementRequest request,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var validation = AnnouncementValidation.ValidateWrite(
            request.Message,
            request.Severity,
            request.Scope,
            request.StartsAt,
            request.EndsAt,
            request.LinkUrl);
        if (!validation.IsValid)
        {
            return Results.BadRequest(ApiResponseFactory.Error(validation.ErrorCode!, validation.ErrorMessage!, httpContext));
        }

        var entity = await dbContext.SiteAnnouncements.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return Results.NotFound(ApiResponseFactory.Error("ANNOUNCEMENT_NOT_FOUND", "找不到公告", httpContext));
        }

        var userId = currentUser.GetRequiredUserId();
        entity.Message = request.Message.Trim();
        entity.Severity = request.Severity;
        entity.Scope = request.Scope;
        entity.SortOrder = request.SortOrder;
        entity.IsEnabled = request.IsEnabled;
        entity.StartsAt = request.StartsAt;
        entity.EndsAt = request.EndsAt;
        entity.LinkUrl = string.IsNullOrWhiteSpace(request.LinkUrl) ? null : request.LinkUrl.Trim();
        entity.LinkLabel = string.IsNullOrWhiteSpace(request.LinkLabel) ? null : request.LinkLabel.Trim();
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedByUserId = userId;

        await dbContext.SaveChangesAsync(ct);
        return Results.Ok(ApiResponseFactory.Success(ToAdminResponse(entity), httpContext));
    }

    private static async Task<IResult> SetAdminAnnouncementEnabledAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        Guid id,
        SetAnnouncementEnabledRequest request,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var entity = await dbContext.SiteAnnouncements.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return Results.NotFound(ApiResponseFactory.Error("ANNOUNCEMENT_NOT_FOUND", "找不到公告", httpContext));
        }

        entity.IsEnabled = request.IsEnabled;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedByUserId = currentUser.GetRequiredUserId();
        await dbContext.SaveChangesAsync(ct);

        return Results.Ok(ApiResponseFactory.Success(ToAdminResponse(entity), httpContext));
    }

    private static async Task<IResult> DeleteAdminAnnouncementAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        Guid id,
        CancellationToken ct = default)
    {
        if (!await IsAdminAsync(currentUser, dbContext, ct))
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var entity = await dbContext.SiteAnnouncements.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return Results.NotFound(ApiResponseFactory.Error("ANNOUNCEMENT_NOT_FOUND", "找不到公告", httpContext));
        }

        dbContext.SiteAnnouncements.Remove(entity);
        await dbContext.SaveChangesAsync(ct);

        return Results.Ok(ApiResponseFactory.Success(new { id, deleted = true }, httpContext));
    }

    private static async Task<IResult> GetAdminConversationsAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        AdminConversationQueryService conversationQueryService,
        int page = 1,
        int pageSize = 50,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var result = await conversationQueryService.ListConversationsAsync(page, pageSize, ct);
        return Results.Ok(ApiResponseFactory.Success(result, httpContext));
    }

    private static async Task<IResult> GetAdminConversationsByListingAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        AdminConversationQueryService conversationQueryService,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var result = await conversationQueryService.ListByListingAsync(page, pageSize, ct);
        return Results.Ok(ApiResponseFactory.Success(result, httpContext));
    }

    private static async Task<IResult> GetAdminConversationMessagesAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        AdminConversationQueryService conversationQueryService,
        Guid conversationId,
        int page = 1,
        int pageSize = 100,
        string? q = null,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var (data, conversationExists) = await conversationQueryService.GetMessagesAsync(
            conversationId,
            page,
            pageSize,
            q,
            ct);

        if (!conversationExists)
        {
            return Results.Json(
                ApiResponseFactory.Error("CONVERSATION_NOT_FOUND", "找不到對話", httpContext),
                statusCode: StatusCodes.Status404NotFound);
        }

        return Results.Ok(ApiResponseFactory.Success(data, httpContext));
    }

    private static async Task<IResult> PostAdminConversationMessageAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        Guid conversationId,
        AdminSendConversationMessageRequest request,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var content = request.Content?.Trim() ?? string.Empty;
        if (content.Length == 0)
        {
            return Results.BadRequest(ApiResponseFactory.Error("MESSAGE_VALIDATION_FAILED", "訊息內容不可為空白。", httpContext));
        }

        if (content.Length > MessagingConstants.MaxMessageContentLength)
        {
            return Results.BadRequest(
                ApiResponseFactory.Error(
                    "MESSAGE_VALIDATION_FAILED",
                    $"訊息長度不可超過 {MessagingConstants.MaxMessageContentLength} 字元。",
                    httpContext));
        }

        var conversation = await dbContext.Conversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct);
        if (conversation is null)
        {
            return Results.Json(
                ApiResponseFactory.Error("CONVERSATION_NOT_FOUND", "找不到對話", httpContext),
                statusCode: StatusCodes.Status404NotFound);
        }

        var senderId = currentUser.GetRequiredUserId();
        var sender = await dbContext.AspNetUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == senderId, ct);
        if (sender is null)
        {
            return Results.Json(
                ApiResponseFactory.Error("USER_NOT_FOUND", "找不到目前使用者", httpContext),
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var now = DateTime.UtcNow;
        var message = new Data.LegacyEntities.Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content,
            CreatedAt = now
        };

        dbContext.Messages.Add(message);
        await dbContext.Conversations
            .Where(c => c.Id == conversationId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.UpdatedAt, now), ct);
        await dbContext.SaveChangesAsync(ct);

        var dto = new MessageItemDto
        {
            Id = message.Id,
            ConversationId = message.ConversationId,
            SenderId = senderId,
            SenderDisplayName = AdminMessageDisplayName,
            Content = message.Content,
            CreatedAt = message.CreatedAt
        };

        return Results.Ok(ApiResponseFactory.Success(dto, httpContext));
    }

    private static async Task<IResult> GetAdminLinePushLogsAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        int page = 1,
        int pageSize = 20,
        string? kind = null,
        bool? success = null,
        string? userId = null,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var fromUtc = from?.Kind switch
        {
            DateTimeKind.Utc => from.Value,
            DateTimeKind.Local => from.Value.ToUniversalTime(),
            _ => from.HasValue ? DateTime.SpecifyKind(from.Value, DateTimeKind.Utc) : DateTime.UtcNow.AddDays(-7)
        };
        var toUtc = to?.Kind switch
        {
            DateTimeKind.Utc => to.Value,
            DateTimeKind.Local => to.Value.ToUniversalTime(),
            _ => to.HasValue ? DateTime.SpecifyKind(to.Value, DateTimeKind.Utc) : (DateTime?)null
        };

        var query = dbContext.LinePushLogs.AsNoTracking()
            .Where(x => x.CreatedAt >= fromUtc);

        if (toUtc.HasValue)
        {
            query = query.Where(x => x.CreatedAt <= toUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(kind))
        {
            var normalizedKind = kind.Trim();
            query = query.Where(x => x.Kind == normalizedKind);
        }

        if (success.HasValue)
        {
            query = query.Where(x => x.Success == success.Value);
        }

        if (!string.IsNullOrWhiteSpace(userId))
        {
            var normalizedUserId = userId.Trim();
            query = query.Where(x => x.UserId == normalizedUserId);
        }

        var totalCount = await query.CountAsync(ct);
        var successCount = await query.CountAsync(x => x.Success, ct);
        var logs = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var userIds = logs
            .Where(x => !string.IsNullOrWhiteSpace(x.UserId))
            .Select(x => x.UserId!)
            .Distinct()
            .ToList();
        var displayNames = userIds.Count == 0
            ? new Dictionary<string, string>()
            : await dbContext.AspNetUsers
                .AsNoTracking()
                .Where(x => userIds.Contains(x.Id))
                .Select(x => new { x.Id, x.DisplayName })
                .ToDictionaryAsync(x => x.Id, x => x.DisplayName, ct);

        var items = logs.Select(log => new AdminLinePushLogItemResponse(
            log.Id,
            log.CreatedAt,
            log.Kind,
            log.UserId,
            log.UserId != null && displayNames.TryGetValue(log.UserId, out var displayName)
                ? displayName
                : null,
            log.LineUserId,
            log.AltText,
            log.Success,
            log.ResultCode,
            log.HttpStatusCode,
            log.ProviderResponse,
            log.ConversationId,
            log.ListingId,
            log.RelatedEntityId)).ToList();

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        var payload = new AdminLinePushLogListResponse(
            items,
            page,
            pageSize,
            totalCount,
            totalPages,
            successCount);
        return Results.Ok(ApiResponseFactory.Success(payload, httpContext));
    }

    private static async Task<IResult> GetAdminSurveysAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = dbContext.SurveyResponses.AsNoTracking().OrderByDescending(x => x.CreatedAt);
        var totalCount = await query.CountAsync(ct);
        var giftClaimed = await dbContext.SurveyResponses.AsNoTracking().CountAsync(x => x.IsGiftEligible, ct);
        var remainingGiftSlots = Math.Max(0, SurveyEndpoints.GiftLimit - giftClaimed);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new AdminSurveyListItemDto(
                x.Id,
                x.CreatedAt,
                x.UserId,
                x.ResidentType,
                x.DisplayName,
                x.Phone,
                x.Building,
                x.Floor,
                x.RatingUi,
                x.RatingListing,
                x.RatingInteraction,
                x.RatingGuide,
                x.RatingPromo,
                x.Channel,
                x.Feedback,
                x.ActivityName,
                x.IsGiftEligible))
            .ToListAsync(ct);

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        var payload = new AdminSurveyListResponse(
            items,
            page,
            pageSize,
            totalCount,
            totalPages,
            remainingGiftSlots,
            SurveyEndpoints.GiftLimit);
        return Results.Ok(ApiResponseFactory.Success(payload, httpContext));
    }

    private static AdminAnnouncementResponse ToAdminResponse(SiteAnnouncement entity) =>
        new(
            entity.Id,
            entity.Message,
            entity.Severity,
            entity.Scope,
            entity.SortOrder,
            entity.IsEnabled,
            entity.StartsAt,
            entity.EndsAt,
            entity.LinkUrl,
            entity.LinkLabel,
            entity.CreatedAt,
            entity.CreatedByUserId,
            entity.UpdatedAt,
            entity.UpdatedByUserId);

    private static ListingStatus ResolveCompletedListingStatus(NeighborGoods.Data.Listings.Listing listing)
    {
        if (listing.IsTradeable)
        {
            return ListingStatus.GivenOrTraded;
        }

        if (listing.IsFree || listing.IsCharity)
        {
            return ListingStatus.Donated;
        }

        return ListingStatus.Sold;
    }

    private static async Task<IResult> SendAdminLineTestPushAsync(
        HttpContext httpContext,
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        ILineMessageSender lineMessageSender,
        LineFlexMessageBuilder flexMessageBuilder,
        IOptions<LineMessagingOptions> lineOptions,
        CancellationToken ct = default)
    {
        var isAdmin = await IsAdminAsync(currentUser, dbContext, ct);
        if (!isAdmin)
        {
            return Results.Json(
                ApiResponseFactory.Error("FORBIDDEN", "僅管理員可存取此資源", httpContext),
                statusCode: StatusCodes.Status403Forbidden);
        }

        var userId = currentUser.GetRequiredUserId();
        var user = await dbContext.AspNetUsers
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new
            {
                x.LineMessagingApiUserId,
                x.LineMessagingApiAuthorizedAt
            })
            .FirstOrDefaultAsync(ct);

        var tokenConfigured = !string.IsNullOrWhiteSpace(lineOptions.Value.ChannelAccessToken);
        var lineUserId = user?.LineMessagingApiUserId;
        var lineBound = !string.IsNullOrWhiteSpace(lineUserId) && user?.LineMessagingApiAuthorizedAt != null;
        var lineUserIdSuffix = string.IsNullOrWhiteSpace(lineUserId)
            ? null
            : lineUserId.Length <= 6
                ? lineUserId
                : $"…{lineUserId[^6..]}";

        if (!tokenConfigured)
        {
            return Results.Ok(ApiResponseFactory.Success(
                new AdminLineTestPushResponse(
                    Success: false,
                    Code: "TOKEN_MISSING",
                    Message: "未設定 ChannelAccessToken。這代表 API 端 token 問題，不是排程問題。",
                    ChannelAccessTokenConfigured: false,
                    LineBound: lineBound,
                    LineMessagingApiUserIdSuffix: lineUserIdSuffix,
                    HttpStatusCode: null,
                    ProviderResponse: null),
                httpContext));
        }

        if (!lineBound || string.IsNullOrWhiteSpace(lineUserId))
        {
            return Results.Ok(ApiResponseFactory.Success(
                new AdminLineTestPushResponse(
                    Success: false,
                    Code: "LINE_NOT_BOUND",
                    Message: "目前登入帳號尚未完成 LINE 官方帳號通知綁定，無法推播給自己。",
                    ChannelAccessTokenConfigured: true,
                    LineBound: false,
                    LineMessagingApiUserIdSuffix: null,
                    HttpStatusCode: null,
                    ProviderResponse: null),
                httpContext));
        }

        var sampleCard = flexMessageBuilder.BuildUnreadMessageCard(
            new LineUnreadMessageItem(
                Guid.Empty,
                "[測試] LINE 推播診斷樣本商品",
                null));

        var pushResult = await lineMessageSender.TryPushFlexAsync(
            lineUserId,
            sampleCard.AltText,
            sampleCard.Contents,
            new LinePushContext(LinePushKinds.AdminTest, UserId: userId),
            ct);

        var message = pushResult.Success
            ? "已送出 sample Flex 給登入者本人。若有收到，代表 token 正常，未讀通知問題較可能在排程／條件。"
            : $"推播失敗：{pushResult.Message}。這較像 token／LINE API 問題，不是排程問題。";

        return Results.Ok(ApiResponseFactory.Success(
            new AdminLineTestPushResponse(
                Success: pushResult.Success,
                Code: pushResult.Code,
                Message: message,
                ChannelAccessTokenConfigured: true,
                LineBound: true,
                LineMessagingApiUserIdSuffix: lineUserIdSuffix,
                HttpStatusCode: pushResult.HttpStatusCode,
                ProviderResponse: pushResult.ProviderResponse),
            httpContext));
    }

    private static async Task<bool> IsAdminAsync(
        ICurrentUserContext currentUser,
        NeighborGoodsDbContext dbContext,
        CancellationToken ct)
    {
        var userId = currentUser.GetRequiredUserId();
        return await dbContext.AspNetUsers
            .AsNoTracking()
            .AnyAsync(x => x.Id == userId && x.Role == AdminRoleCode, ct);
    }
}
