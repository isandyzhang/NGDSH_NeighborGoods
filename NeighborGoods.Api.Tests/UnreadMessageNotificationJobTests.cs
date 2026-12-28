using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NeighborGoods.Data.LegacyEntities;
using NeighborGoods.Workers.Messaging;

namespace NeighborGoods.Api.Tests;

[Collection("ListingApiTests")]
public sealed class UnreadMessageNotificationJobTests(SqlServerContainerFixture fixture)
{
    private const string UserA = "test-user-confirmed";
    private const string UserB = "test-user-other";
    private const string UnconfirmedUser = "test-user-unconfirmed";
    private static readonly Guid ListingId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Theory]
    [InlineData(UserA, UserB)]
    [InlineData(UserB, UserA)]
    public async Task EmailJob_NotifiesOnlyTheRecipientOnce(string senderId, string recipientId)
    {
        using var factory = new ListingApiFactory(fixture.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NeighborGoodsDbContext>();
        var job = scope.ServiceProvider.GetRequiredService<UnreadMessageEmailNotificationJob>();

        AddConversation(db, UserA, UserB, senderId, DateTime.UtcNow.AddMinutes(-10));
        await db.SaveChangesAsync();

        await job.RunOnceAsync();

        var recipient = await db.AspNetUsers.SingleAsync(x => x.Id == recipientId);
        var sender = await db.AspNetUsers.SingleAsync(x => x.Id == senderId);
        Assert.NotNull(recipient.EmailNotificationLastSentAt);
        Assert.Null(sender.EmailNotificationLastSentAt);

        var firstSentAt = recipient.EmailNotificationLastSentAt;
        await job.RunOnceAsync();
        Assert.Equal(firstSentAt, recipient.EmailNotificationLastSentAt);
    }

    [Fact]
    public async Task EmailJob_SkipsReadAndTooRecentMessages()
    {
        using var factory = new ListingApiFactory(fixture.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NeighborGoodsDbContext>();
        var job = scope.ServiceProvider.GetRequiredService<UnreadMessageEmailNotificationJob>();
        var now = DateTime.UtcNow;

        var readByA = AddConversation(db, UserA, UserB, UserB, now.AddMinutes(-10));
        readByA.Participant1LastReadAt = now.AddMinutes(-9);
        var readByB = AddConversation(db, UserA, UserB, UserA, now.AddMinutes(-10));
        readByB.Participant2LastReadAt = now.AddMinutes(-9);
        AddConversation(db, UserA, UserB, UserA, now.AddMinutes(-1));
        AddConversation(db, UserA, UnconfirmedUser, UserA, now.AddMinutes(-10));
        await db.SaveChangesAsync();

        await job.RunOnceAsync();

        Assert.False(await db.AspNetUsers.AnyAsync(x => x.EmailNotificationLastSentAt != null));
    }

    [Fact]
    public async Task LineJob_NotifiesTheRecipientWithConversation()
    {
        using var factory = new ListingApiFactory(fixture.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NeighborGoodsDbContext>();
        var job = scope.ServiceProvider.GetRequiredService<UnreadMessageLineNotificationJob>();

        foreach (var user in await db.AspNetUsers.Where(x => x.Id == UserA || x.Id == UserB).ToListAsync())
        {
            user.LineMessagingApiUserId = $"line-{user.Id}";
            user.LineMessagingApiAuthorizedAt = DateTime.UtcNow.AddDays(-1);
        }

        var conversation = AddConversation(db, UserA, UserB, UserA, DateTime.UtcNow.AddMinutes(-10));
        await db.SaveChangesAsync();

        await job.RunOnceAsync();
        await job.RunOnceAsync();

        var push = Assert.Single(FakeLineMessageSender.PushFlexMessages);
        Assert.Equal($"line-{UserB}", push.UserId);
        Assert.Equal(conversation.Id, push.Context.ConversationId);
        Assert.Equal(ListingId, push.Context.ListingId);
    }

    private static Conversation AddConversation(
        NeighborGoodsDbContext db,
        string participant1Id,
        string participant2Id,
        string senderId,
        DateTime sentAt)
    {
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            ListingId = ListingId,
            Participant1Id = participant1Id,
            Participant2Id = participant2Id,
            CreatedAt = sentAt,
            UpdatedAt = sentAt
        };
        conversation.Messages.Add(new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            SenderId = senderId,
            Content = "hello",
            CreatedAt = sentAt
        });
        db.Conversations.Add(conversation);
        return conversation;
    }
}
