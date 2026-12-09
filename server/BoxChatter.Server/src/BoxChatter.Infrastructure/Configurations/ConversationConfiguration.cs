using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="Conversation"/> entity.
    /// </summary>
    public class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<Conversation> builder)
        {
            builder.ToTable("Conversations");

            builder.HasKey(c => c.Id);
            builder.Property(c => c.Id).ValueGeneratedNever();

            builder.Property(c => c.Type)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(c => c.Name)
                .HasMaxLength(100)
                .IsRequired(false);

            builder.Property(c => c.AvatarUrl)
                .HasMaxLength(500)
                .IsRequired(false);

            builder.Property(c => c.ThemeColor)
                .HasMaxLength(16)
                .IsRequired(false);

            builder.Property(c => c.LastMessageId)
                .IsRequired(false);

            builder.Property(c => c.UpdatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.Property(c => c.CreatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.HasOne(c => c.LastMessage)
                .WithMany()
                .HasForeignKey(c => c.LastMessageId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasIndex(c => c.UpdatedAt)
                .IsDescending()
                .HasDatabaseName("IX_Conversations_UpdatedAt");
        }
    }
}
