using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="Notification"/> entity.
    /// </summary>
    public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.ToTable("Notifications");

            builder.HasKey(n => n.Id);
            builder.Property(n => n.Id).ValueGeneratedNever();

            builder.Property(n => n.Type)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(n => n.ReferenceId)
                .IsRequired();

            builder.Property(n => n.SecondaryReferenceId)
                .IsRequired(false);

            builder.Property(n => n.IsRead)
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(n => n.CreatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.HasOne(n => n.Recipient)
                .WithMany()
                .HasForeignKey(n => n.RecipientId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(n => n.Actor)
                .WithMany()
                .HasForeignKey(n => n.ActorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(n => new { n.RecipientId, n.IsRead, n.CreatedAt, n.Id })
                .IsDescending(false, false, true, true)
                .HasDatabaseName("IX_Notifications_RecipientId_IsRead_CreatedAt_Id");

            builder.HasQueryFilter(n => !n.Recipient.IsDeleted && !n.Actor.IsDeleted);
        }
    }
}
