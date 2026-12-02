using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="Message"/> entity.
    /// </summary>
    public class MessageConfiguration : IEntityTypeConfiguration<Message>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<Message> builder)
        {
            builder.ToTable("Messages");

            builder.HasKey(m => m.Id);
            builder.Property(m => m.Id).ValueGeneratedNever();

            builder.Property(m => m.Content)
                .HasColumnType("nvarchar(max)")
                .IsRequired(false);

            builder.Property(m => m.MediaUrl)
                .HasMaxLength(500)
                .IsRequired(false);

            builder.Property(m => m.MediaPublicId)
                .HasMaxLength(255)
                .IsRequired(false);

            builder.Property(m => m.MessageType)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(m => m.IsDeleted)
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(m => m.DeletedAt)
                .HasColumnType("datetime2")
                .IsRequired(false);

            builder.Property(m => m.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.HasOne(m => m.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(m => new { m.ConversationId, m.CreatedAt, m.Id })
                .IsDescending(false, true, true)
                .HasDatabaseName("IX_Messages_ConversationId_CreatedAt_Id");

            builder.HasQueryFilter(m => !m.Sender.IsDeleted);
        }
    }
}
