using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="PostMedia"/> entity.
    /// </summary>
    public class PostMediaConfiguration : IEntityTypeConfiguration<PostMedia>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<PostMedia> builder)
        {
            builder.ToTable("PostMedia");

            builder.HasKey(pm => pm.Id);
            builder.Property(pm => pm.Id).ValueGeneratedNever();

            builder.Property(pm => pm.Url)
                .HasMaxLength(500)
                .IsRequired();

            builder.Property(pm => pm.PublicId)
                .HasMaxLength(255)
                .IsRequired(false);

            builder.Property(pm => pm.MediaType)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(pm => pm.Width)
                .IsRequired(false);

            builder.Property(pm => pm.Height)
                .IsRequired(false);

            builder.Property(pm => pm.SortOrder)
                .IsRequired();

            builder.HasOne(pm => pm.Post)
                .WithMany(p => p.MediaItems)
                .HasForeignKey(pm => pm.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(pm => new { pm.PostId, pm.SortOrder })
                .IsDescending(false, false)
                .HasDatabaseName("IX_PostMedia_PostId_SortOrder");

            builder.HasQueryFilter(pm => !pm.Post.IsDeleted && !pm.Post.User.IsDeleted);
        }
    }
}
