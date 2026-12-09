using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="Post"/> entity.
    /// </summary>
    public class PostConfiguration : IEntityTypeConfiguration<Post>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<Post> builder)
        {
            builder.ToTable("Posts");

            builder.HasKey(p => p.Id);
            builder.Property(p => p.Id).ValueGeneratedNever();

            builder.Property(p => p.Content)
                .HasColumnType("nvarchar(max)")
                .IsRequired(false);

            builder.Property(p => p.Privacy)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(p => p.IsDeleted)
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(p => p.DeletedAt)
                .HasColumnType("datetime2")
                .IsRequired(false);

            builder.Property(p => p.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(p => p.UpdatedAt)
                .HasColumnType("datetime2")
                .IsRequired(false);

            builder.Property(p => p.ExternalSource)
                .HasMaxLength(32)
                .IsRequired(false);

            builder.Property(p => p.ExternalSourceName)
                .HasMaxLength(100)
                .IsRequired(false);

            builder.Property(p => p.ExternalPostId)
                .HasMaxLength(256)
                .IsRequired(false);

            builder.Property(p => p.ExternalUrl)
                .HasMaxLength(500)
                .IsRequired(false);

            builder.HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(p => new { p.IsDeleted, p.CreatedAt, p.Id })
                .IsDescending(false, true, true)
                .IncludeProperties(p => new { p.UserId, p.Privacy, p.ExternalSource })
                .HasDatabaseName("IX_Posts_IsDeleted_CreatedAt_Id");

            builder.HasIndex(p => new { p.UserId, p.IsDeleted, p.CreatedAt })
                .IsDescending(false, false, true)
                .HasDatabaseName("IX_Posts_UserId_IsDeleted_CreatedAt");

            builder.HasIndex(p => new { p.ExternalSource, p.ExternalPostId })
                .IsUnique()
                .HasFilter("[ExternalSource] IS NOT NULL AND [ExternalPostId] IS NOT NULL")
                .HasDatabaseName("IX_Posts_ExternalSource_ExternalPostId");

            builder.HasQueryFilter(p => !p.IsDeleted && !p.User.IsDeleted);
        }
    }
}
