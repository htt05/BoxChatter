using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="PostLike"/> entity.
    /// </summary>
    public class PostLikeConfiguration : IEntityTypeConfiguration<PostLike>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<PostLike> builder)
        {
            builder.ToTable("PostLikes");

            builder.HasKey(pl => new { pl.PostId, pl.UserId });

            builder.Property(pl => pl.CreatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.HasOne(pl => pl.Post)
                .WithMany(p => p.Likes)
                .HasForeignKey(pl => pl.PostId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(pl => pl.User)
                .WithMany()
                .HasForeignKey(pl => pl.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasQueryFilter(pl => !pl.Post.IsDeleted && !pl.User.IsDeleted && !pl.Post.User.IsDeleted);
        }
    }
}
