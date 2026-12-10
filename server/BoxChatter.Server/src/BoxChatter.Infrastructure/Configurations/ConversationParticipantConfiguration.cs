using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="ConversationParticipant"/> entity.
    /// </summary>
    public class ConversationParticipantConfiguration : IEntityTypeConfiguration<ConversationParticipant>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<ConversationParticipant> builder)
        {
            builder.ToTable("ConversationParticipants");

            builder.HasKey(cp => new { cp.ConversationId, cp.UserId });

            builder.Property(cp => cp.Role)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(cp => cp.JoinedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.Property(cp => cp.LastReadMessageId)
                .IsRequired(false);

            builder.Property(cp => cp.LastReadAt)
                .HasColumnType("datetime(6)")
                .IsRequired(false);

            builder.HasOne(cp => cp.Conversation)
                .WithMany(c => c.Participants)
                .HasForeignKey(cp => cp.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(cp => cp.User)
                .WithMany()
                .HasForeignKey(cp => cp.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(cp => cp.LastReadMessage)
                .WithMany()
                .HasForeignKey(cp => cp.LastReadMessageId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasIndex(cp => new { cp.UserId, cp.ConversationId })
                .HasDatabaseName("IX_ConversationParticipants_UserId_ConversationId");

            builder.HasQueryFilter(cp => !cp.User.IsDeleted);
        }
    }
}
