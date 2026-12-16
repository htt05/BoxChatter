using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="UserPushSubscription"/> entity.
    /// </summary>
    public class UserPushSubscriptionConfiguration : IEntityTypeConfiguration<UserPushSubscription>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<UserPushSubscription> builder)
        {
            builder.ToTable("UserPushSubscriptions");

            builder.HasKey(s => s.Id);
            builder.Property(s => s.Id).ValueGeneratedNever();

            builder.Property(s => s.UserId)
                .IsRequired();

            builder.Property(s => s.Endpoint)
                .HasMaxLength(1024)
                .IsRequired();

            builder.Property(s => s.EndpointHash)
                .HasMaxLength(64)
                .IsRequired();

            builder.Property(s => s.P256dh)
                .HasMaxLength(256)
                .IsRequired();

            builder.Property(s => s.Auth)
                .HasMaxLength(128)
                .IsRequired();

            builder.Property(s => s.UserAgent)
                .HasMaxLength(256)
                .IsRequired(false);

            builder.Property(s => s.CreatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.Property(s => s.UpdatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.Property(s => s.LastUsedAt)
                .HasColumnType("datetime(6)")
                .IsRequired(false);

            builder.HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(s => s.EndpointHash)
                .IsUnique()
                .HasDatabaseName("IX_UserPushSubscriptions_EndpointHash");

            builder.HasIndex(s => s.UserId)
                .HasDatabaseName("IX_UserPushSubscriptions_UserId");

            builder.HasQueryFilter(s => !s.User.IsDeleted);
        }
    }
}
