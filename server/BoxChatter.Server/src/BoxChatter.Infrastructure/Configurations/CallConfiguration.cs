using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="Call"/> entity.
    /// </summary>
    public class CallConfiguration : IEntityTypeConfiguration<Call>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<Call> builder)
        {
            builder.ToTable("Calls");

            builder.HasKey(c => c.Id);
            builder.Property(c => c.Id).ValueGeneratedNever();

            builder.Property(c => c.Status)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(c => c.EndReason)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(c => c.StartedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.Property(c => c.AnsweredAt)
                .HasColumnType("datetime(6)")
                .IsRequired(false);

            builder.Property(c => c.EndedAt)
                .HasColumnType("datetime(6)")
                .IsRequired(false);

            builder.Property(c => c.DurationSeconds)
                .HasDefaultValue(0)
                .IsRequired();

            builder.Property(c => c.CreatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.HasOne(c => c.Conversation)
                .WithMany()
                .HasForeignKey(c => c.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(c => c.Caller)
                .WithMany()
                .HasForeignKey(c => c.CallerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.Callee)
                .WithMany()
                .HasForeignKey(c => c.CalleeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(c => new { c.ConversationId, c.StartedAt })
                .IsDescending(false, true)
                .HasDatabaseName("IX_Calls_ConversationId_StartedAt");

            builder.HasIndex(c => c.CallerId)
                .HasDatabaseName("IX_Calls_CallerId");

            builder.HasIndex(c => c.CalleeId)
                .HasDatabaseName("IX_Calls_CalleeId");
        }
    }
}
