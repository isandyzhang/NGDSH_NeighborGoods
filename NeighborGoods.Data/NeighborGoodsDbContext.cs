using Microsoft.EntityFrameworkCore;
using NeighborGoods.Data.Announcements;
using NeighborGoods.Data.LegacyEntities;
using NeighborGoods.Data.Line;
using NeighborGoods.Data.Listings;
using NeighborGoods.Data.Notifications;
using NeighborGoods.Data.Surveys;
using ListingEntity = NeighborGoods.Data.Listings.Listing;

namespace NeighborGoods.Data;

public sealed class NeighborGoodsDbContext(DbContextOptions<NeighborGoodsDbContext> options) : DbContext(options)
{
    public DbSet<AdminMessage> AdminMessages => Set<AdminMessage>();
    public DbSet<AspNetRole> AspNetRoles => Set<AspNetRole>();
    public DbSet<AspNetRoleClaim> AspNetRoleClaims => Set<AspNetRoleClaim>();
    public DbSet<AspNetUser> AspNetUsers => Set<AspNetUser>();
    public DbSet<AspNetUserClaim> AspNetUserClaims => Set<AspNetUserClaim>();
    public DbSet<AspNetUserLogin> AspNetUserLogins => Set<AspNetUserLogin>();
    public DbSet<AspNetUserToken> AspNetUserTokens => Set<AspNetUserToken>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<EmailVerificationChallenge> EmailVerificationChallenges => Set<EmailVerificationChallenge>();
    public DbSet<LineBindingPending> LineBindingPendings => Set<LineBindingPending>();
    public DbSet<LineTransactionGroup> LineTransactionGroups => Set<LineTransactionGroup>();
    public DbSet<ListingCategory> ListingCategories => Set<ListingCategory>();
    public DbSet<ListingCondition> ListingConditions => Set<ListingCondition>();
    public DbSet<ListingResidence> ListingResidences => Set<ListingResidence>();
    public DbSet<ListingPickupLocation> ListingPickupLocations => Set<ListingPickupLocation>();
    public DbSet<ListingEntity> Listings => Set<ListingEntity>();
    public DbSet<ListingFavorite> ListingFavorites => Set<ListingFavorite>();
    public DbSet<ListingImage> ListingImages => Set<ListingImage>();
    public DbSet<ListingTopSubmission> ListingTopSubmissions => Set<ListingTopSubmission>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<SiteAnnouncement> SiteAnnouncements => Set<SiteAnnouncement>();
    public DbSet<LinePushLog> LinePushLogs => Set<LinePushLog>();
    public DbSet<SurveyResponse> SurveyResponses => Set<SurveyResponse>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AdminMessage>(entity =>
        {
            entity.HasIndex(e => e.SenderId, "IX_AdminMessages_SenderId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Content).HasMaxLength(1000);

            entity.HasOne(d => d.Sender).WithMany(p => p.AdminMessages)
                .HasForeignKey(d => d.SenderId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<AspNetRole>(entity =>
        {
            entity.HasIndex(e => e.NormalizedName, "RoleNameIndex")
                .IsUnique()
                .HasFilter("([NormalizedName] IS NOT NULL)");

            entity.Property(e => e.Name).HasMaxLength(256);
            entity.Property(e => e.NormalizedName).HasMaxLength(256);
        });

        modelBuilder.Entity<AspNetRoleClaim>(entity =>
        {
            entity.HasIndex(e => e.RoleId, "IX_AspNetRoleClaims_RoleId");

            entity.HasOne(d => d.Role).WithMany(p => p.AspNetRoleClaims).HasForeignKey(d => d.RoleId);
        });

        modelBuilder.Entity<AspNetUser>(entity =>
        {
            entity.HasIndex(e => e.NormalizedEmail, "EmailIndex");

            entity.HasIndex(e => e.NormalizedUserName, "UserNameIndex")
                .IsUnique()
                .HasFilter("([NormalizedUserName] IS NOT NULL)");

            entity.Property(e => e.DisplayName).HasMaxLength(50);
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.LineContactId).HasMaxLength(32);
            entity.Property(e => e.LineUserId).HasMaxLength(100);
            entity.Property(e => e.NormalizedEmail).HasMaxLength(256);
            entity.Property(e => e.NormalizedUserName).HasMaxLength(256);
            entity.Property(e => e.QuickResponderP75Minutes);
            entity.Property(e => e.IsQuickResponder).HasDefaultValue(false);
            entity.Property(e => e.UserName).HasMaxLength(256);

            entity.HasMany(d => d.Roles).WithMany(p => p.Users)
                .UsingEntity<Dictionary<string, object>>(
                    "AspNetUserRole",
                    r => r.HasOne<AspNetRole>().WithMany().HasForeignKey("RoleId"),
                    l => l.HasOne<AspNetUser>().WithMany().HasForeignKey("UserId"),
                    j =>
                    {
                        j.HasKey("UserId", "RoleId");
                        j.ToTable("AspNetUserRoles");
                        j.HasIndex(new[] { "RoleId" }, "IX_AspNetUserRoles_RoleId");
                    });
        });

        modelBuilder.Entity<AspNetUserClaim>(entity =>
        {
            entity.HasIndex(e => e.UserId, "IX_AspNetUserClaims_UserId");

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserClaims).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUserLogin>(entity =>
        {
            entity.HasKey(e => new { e.LoginProvider, e.ProviderKey });

            entity.HasIndex(e => e.UserId, "IX_AspNetUserLogins_UserId");

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserLogins).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUserToken>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.LoginProvider, e.Name });

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserTokens).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.HasIndex(e => e.ListingId, "IX_Conversations_ListingId");

            entity.HasIndex(e => new { e.Participant1Id, e.Participant2Id, e.ListingId }, "IX_Conversations_Participant1Id_Participant2Id_ListingId");

            entity.HasIndex(e => e.Participant2Id, "IX_Conversations_Participant2Id");

            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Listing).WithMany(p => p.Conversations)
                .HasForeignKey(d => d.ListingId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Participant1).WithMany(p => p.ConversationParticipant1s)
                .HasForeignKey(d => d.Participant1Id)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Participant2).WithMany(p => p.ConversationParticipant2s)
                .HasForeignKey(d => d.Participant2Id)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<EmailVerificationChallenge>(entity =>
        {
            entity.ToTable("EmailVerificationChallenges");
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.NormalizedEmail).HasMaxLength(256).IsRequired();
            entity.Property(e => e.CodeHash).HasMaxLength(128).IsRequired();

            entity.HasIndex(e => new { e.Purpose, e.NormalizedEmail, e.ConsumedAt, e.ExpiresAt }, "IX_EmailVerificationChallenges_Purpose_Email_Consumed_Expires");
            entity.HasIndex(e => new { e.UserId, e.Purpose, e.ConsumedAt }, "IX_EmailVerificationChallenges_User_Purpose_Consumed");
        });

        modelBuilder.Entity<LineBindingPending>(entity =>
        {
            entity.ToTable("LineBindingPending");

            entity.HasIndex(e => e.LineUserId, "IX_LineBindingPending_LineUserId");

            entity.HasIndex(e => e.Token, "IX_LineBindingPending_Token").IsUnique();

            entity.HasIndex(e => e.UserId, "IX_LineBindingPending_UserId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Token).HasMaxLength(32);

            entity.HasOne(d => d.User).WithMany(p => p.LineBindingPendings).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<LineTransactionGroup>(entity =>
        {
            entity.ToTable("LineTransactionGroups");
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.GroupId).HasMaxLength(64).IsRequired();
            entity.HasIndex(e => e.GroupId).IsUnique();
            entity.HasIndex(e => e.IsActive);
        });

        modelBuilder.Entity<ListingCategory>(entity =>
        {
            entity.ToTable("ListingCategories");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CodeKey).HasMaxLength(64).IsRequired();
            entity.Property(e => e.DisplayName).HasMaxLength(128).IsRequired();
            entity.HasIndex(e => e.CodeKey).IsUnique();
        });

        modelBuilder.Entity<ListingCondition>(entity =>
        {
            entity.ToTable("ListingConditions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CodeKey).HasMaxLength(64).IsRequired();
            entity.Property(e => e.DisplayName).HasMaxLength(128).IsRequired();
            entity.HasIndex(e => e.CodeKey).IsUnique();
        });

        modelBuilder.Entity<ListingResidence>(entity =>
        {
            entity.ToTable("ListingResidences");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CodeKey).HasMaxLength(64).IsRequired();
            entity.Property(e => e.DisplayName).HasMaxLength(128).IsRequired();
            entity.Property(e => e.City).HasMaxLength(32);
            entity.Property(e => e.District).HasMaxLength(32);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.HasIndex(e => e.CodeKey).IsUnique();
        });

        modelBuilder.Entity<ListingPickupLocation>(entity =>
        {
            entity.ToTable("ListingPickupLocations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CodeKey).HasMaxLength(64).IsRequired();
            entity.Property(e => e.DisplayName).HasMaxLength(128).IsRequired();
            entity.HasIndex(e => e.CodeKey).IsUnique();
            entity.HasIndex(e => e.ResidenceId, "IX_ListingPickupLocations_ResidenceId");

            entity.HasOne(d => d.Residence)
                .WithMany(p => p.PickupLocations)
                .HasForeignKey(d => d.ResidenceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ListingEntity>(entity =>
        {
            entity.ToTable("Listings");
            entity.HasIndex(e => e.BuyerId, "IX_Listings_BuyerId");

            entity.HasIndex(e => e.SellerId, "IX_Listings_SellerId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Category).HasDefaultValue(9);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.PickupLocation).HasDefaultValue(3);
            entity.Property(e => e.PickupLocationText).HasMaxLength(80);
            entity.Property(e => e.Price).HasColumnType("decimal(18, 0)");
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.CategoryInfo)
                .WithMany(c => c.Listings)
                .HasForeignKey(d => d.Category)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.ConditionInfo)
                .WithMany(c => c.Listings)
                .HasForeignKey(d => d.Condition)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.ResidenceInfo)
                .WithMany(c => c.Listings)
                .HasForeignKey(d => d.Residence)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.PickupLocationInfo)
                .WithMany(c => c.Listings)
                .HasForeignKey(d => d.PickupLocation)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.Buyer).WithMany(p => p.ListingBuyers).HasForeignKey(d => d.BuyerId);

            entity.HasOne(d => d.Seller).WithMany(p => p.ListingSellers).HasForeignKey(d => d.SellerId);
        });

        modelBuilder.Entity<ListingFavorite>(entity =>
        {
            entity.ToTable("ListingFavorites");
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.HasIndex(e => e.ListingId, "IX_ListingFavorites_ListingId");
            entity.HasIndex(e => new { e.UserId, e.CategorySnapshot, e.CreatedAt }, "IX_ListingFavorites_UserId_CategorySnapshot_CreatedAt");
            entity.HasIndex(e => new { e.UserId, e.ListingId }, "IX_ListingFavorites_UserId_ListingId").IsUnique();

            entity.HasOne(d => d.Listing)
                .WithMany(p => p.Favorites)
                .HasForeignKey(d => d.ListingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.User)
                .WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ListingImage>(entity =>
        {
            entity.HasIndex(e => e.ListingId, "IX_ListingImages_ListingId");

            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Listing).WithMany(p => p.ListingImages).HasForeignKey(d => d.ListingId);
        });

        modelBuilder.Entity<ListingTopSubmission>(entity =>
        {
            entity.HasIndex(e => e.CreatedAt, "IX_ListingTopSubmissions_CreatedAt");

            entity.HasIndex(e => e.ListingId, "IX_ListingTopSubmissions_ListingId");

            entity.HasIndex(e => e.ReviewedByAdminId, "IX_ListingTopSubmissions_ReviewedByAdminId");

            entity.HasIndex(e => e.Status, "IX_ListingTopSubmissions_Status");

            entity.HasIndex(e => e.UserId, "IX_ListingTopSubmissions_UserId");

            entity.Property(e => e.FeedbackDetail).HasMaxLength(1000);
            entity.Property(e => e.FeedbackTitle).HasMaxLength(200);
            entity.Property(e => e.PhotoBlobName).HasMaxLength(500);

            entity.HasOne(d => d.Listing).WithMany(p => p.ListingTopSubmissions).HasForeignKey(d => d.ListingId);

            entity.HasOne(d => d.ReviewedByAdmin).WithMany(p => p.ListingTopSubmissionReviewedByAdmins).HasForeignKey(d => d.ReviewedByAdminId);

            entity.HasOne(d => d.User).WithMany(p => p.ListingTopSubmissionUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasIndex(e => e.ConversationId, "IX_Messages_ConversationId");

            entity.HasIndex(e => e.SenderId, "IX_Messages_SenderId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Content).HasMaxLength(1000);

            entity.HasOne(d => d.Conversation).WithMany(p => p.Messages).HasForeignKey(d => d.ConversationId);

            entity.HasOne(d => d.Sender).WithMany(p => p.Messages)
                .HasForeignKey(d => d.SenderId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<PurchaseRequest>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ResponseReason).HasMaxLength(500);

            entity.HasIndex(
                    e => new { e.ListingId, e.Status },
                    "IX_PurchaseRequests_ListingId_Status")
                .HasFilter("([Status]=(0))")
                .IsUnique();

            entity.HasIndex(e => new { e.ListingId, e.CreatedAt }, "IX_PurchaseRequests_ListingId_CreatedAt");
            entity.HasIndex(e => new { e.SellerId, e.Status }, "IX_PurchaseRequests_SellerId_Status");
            entity.HasIndex(e => e.ConversationId, "IX_PurchaseRequests_ConversationId");
            entity.HasIndex(e => e.BuyerId, "IX_PurchaseRequests_BuyerId");

            entity.HasOne(d => d.Listing)
                .WithMany(p => p.PurchaseRequests)
                .HasForeignKey(d => d.ListingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Conversation)
                .WithMany(p => p.PurchaseRequests)
                .HasForeignKey(d => d.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Buyer)
                .WithMany(p => p.PurchaseRequestBuyers)
                .HasForeignKey(d => d.BuyerId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Seller)
                .WithMany(p => p.PurchaseRequestSellers)
                .HasForeignKey(d => d.SellerId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasIndex(e => e.BuyerId, "IX_Reviews_BuyerId");

            entity.HasIndex(e => new { e.ListingId, e.BuyerId }, "IX_Reviews_ListingId_BuyerId");

            entity.HasIndex(e => e.SellerId, "IX_Reviews_SellerId");

            entity.HasIndex(e => new { e.PurchaseRequestId, e.ReviewerId }, "IX_Reviews_PurchaseRequestId_ReviewerId")
                .IsUnique()
                .HasFilter("[PurchaseRequestId] IS NOT NULL AND [ReviewerId] IS NOT NULL");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Content).HasMaxLength(500);
            entity.Property(e => e.ReviewerId).HasMaxLength(450);

            entity.HasOne(d => d.Buyer).WithMany(p => p.ReviewBuyers)
                .HasForeignKey(d => d.BuyerId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Listing).WithMany(p => p.Reviews).HasForeignKey(d => d.ListingId);

            entity.HasOne(d => d.Seller).WithMany(p => p.ReviewSellers)
                .HasForeignKey(d => d.SellerId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.PurchaseRequest)
                .WithMany(p => p.Reviews)
                .HasForeignKey(d => d.PurchaseRequestId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<SiteAnnouncement>(entity =>
        {
            entity.ToTable("SiteAnnouncements");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Message).HasMaxLength(500).IsRequired();
            entity.Property(e => e.LinkUrl).HasMaxLength(2048);
            entity.Property(e => e.LinkLabel).HasMaxLength(64);
            entity.Property(e => e.CreatedByUserId).HasMaxLength(450);
            entity.Property(e => e.UpdatedByUserId).HasMaxLength(450);
            entity.HasIndex(e => new { e.IsEnabled, e.StartsAt, e.EndsAt, e.SortOrder }, "IX_SiteAnnouncements_Active_Display");
        });

        modelBuilder.Entity<LinePushLog>(entity =>
        {
            entity.ToTable("LinePushLogs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.UserId).HasMaxLength(450);
            entity.Property(e => e.LineUserId).HasMaxLength(128).IsRequired();
            entity.Property(e => e.Kind).HasMaxLength(32).IsRequired();
            entity.Property(e => e.AltText).HasMaxLength(200).IsRequired();
            entity.Property(e => e.ResultCode).HasMaxLength(64).IsRequired();
            entity.Property(e => e.ProviderResponse).HasMaxLength(2000);
            entity.HasIndex(e => e.CreatedAt, "IX_LinePushLogs_CreatedAt");
            entity.HasIndex(e => new { e.Kind, e.CreatedAt }, "IX_LinePushLogs_Kind_CreatedAt");
            entity.HasIndex(e => new { e.UserId, e.CreatedAt }, "IX_LinePushLogs_UserId_CreatedAt");
        });

        modelBuilder.Entity<SurveyResponse>(entity =>
        {
            entity.ToTable("SurveyResponses");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ResidentType).HasMaxLength(32).IsRequired();
            entity.Property(e => e.DisplayName).HasMaxLength(100);
            entity.Property(e => e.Phone).HasMaxLength(32);
            entity.Property(e => e.Building).HasMaxLength(16);
            entity.Property(e => e.RatingUi).HasMaxLength(16).IsRequired();
            entity.Property(e => e.RatingListing).HasMaxLength(16).IsRequired();
            entity.Property(e => e.RatingInteraction).HasMaxLength(16).IsRequired();
            entity.Property(e => e.RatingGuide).HasMaxLength(16).IsRequired();
            entity.Property(e => e.RatingPromo).HasMaxLength(16).IsRequired();
            entity.Property(e => e.Channel).HasMaxLength(32).IsRequired();
            entity.Property(e => e.Feedback).HasMaxLength(2000);
            entity.Property(e => e.ActivityName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.UserId).HasMaxLength(450).IsRequired();
            entity.Property(e => e.IsGiftEligible).HasDefaultValue(false);
            entity.HasIndex(e => e.CreatedAt, "IX_SurveyResponses_CreatedAt");
            entity.HasIndex(e => e.IsGiftEligible, "IX_SurveyResponses_IsGiftEligible");
            entity.HasIndex(e => e.UserId, "IX_SurveyResponses_UserId").IsUnique();
        });
    }
}
