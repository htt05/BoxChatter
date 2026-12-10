using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="Friendship"/> entity.
    /// </summary>
    public class FriendshipConfiguration : IEntityTypeConfiguration<Friendship>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<Friendship> builder)
        {
            builder.ToTable("Friendships", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint(
                    "CK_Friendships_NoSelfFriendship",
                    "`RequesterId` <> `AddresseeId`");
            });

            builder.HasKey(f => f.Id);
            builder.Property(f => f.Id).ValueGeneratedNever();

            builder.Property(f => f.Status)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(f => f.CreatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.Property(f => f.UpdatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.HasOne(f => f.Requester)
                .WithMany(u => u.SentFriendRequests)
                .HasForeignKey(f => f.RequesterId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(f => f.Addressee)
                .WithMany(u => u.ReceivedFriendRequests)
                .HasForeignKey(f => f.AddresseeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(f => new { f.RequesterId, f.AddresseeId })
                .IsUnique()
                .HasDatabaseName("IX_Friendships_RequesterId_AddresseeId");

            builder.Property<Guid>("PairUser1Id")
                .HasComputedColumnSql(
                    "CASE WHEN `RequesterId` < `AddresseeId` THEN `RequesterId` ELSE `AddresseeId` END",
                    stored: true);

            builder.Property<Guid>("PairUser2Id")
                .HasComputedColumnSql(
                    "CASE WHEN `RequesterId` < `AddresseeId` THEN `AddresseeId` ELSE `RequesterId` END",
                    stored: true);

            builder.HasIndex("PairUser1Id", "PairUser2Id")
                .IsUnique()
                .HasDatabaseName("IX_Friendships_UserPair_Unique");

            builder.HasIndex(f => new { f.AddresseeId, f.Status })
                .HasDatabaseName("IX_Friendships_AddresseeId_Status");

            builder.HasIndex(f => new { f.RequesterId, f.Status })
                .HasDatabaseName("IX_Friendships_RequesterId_Status");

            builder.HasQueryFilter(f => !f.Requester.IsDeleted && !f.Addressee.IsDeleted);
        }
    }
}
