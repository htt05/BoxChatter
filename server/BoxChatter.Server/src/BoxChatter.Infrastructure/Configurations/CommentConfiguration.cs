using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="Comment"/> entity.
    /// </summary>
    public class CommentConfiguration : IEntityTypeConfiguration<Comment>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<Comment> builder)
        {
            builder.ToTable("Comments");

            builder.HasKey(c => c.Id);
            builder.Property(c => c.Id).ValueGeneratedNever();

            builder.Property(c => c.Content)
                .HasMaxLength(1000)
                .IsRequired();

            builder.Property(c => c.IsDeleted)
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(c => c.DeletedAt)
                .HasColumnType("datetime(6)")
                .IsRequired(false);

            builder.Property(c => c.CreatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.Property(c => c.UpdatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired(false);

            builder.HasOne(c => c.Post)
                .WithMany(p => p.Comments)
                .HasForeignKey(c => c.PostId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.ParentComment)
                .WithMany(c => c.Replies)
                .HasForeignKey(c => c.ParentCommentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(c => new { c.PostId, c.IsDeleted, c.CreatedAt, c.Id })
                .IsDescending(false, false, false, false)
                .HasDatabaseName("IX_Comments_PostId_IsDeleted_CreatedAt_Id");

            builder.HasQueryFilter(c => !c.IsDeleted && !c.Post.IsDeleted && !c.User.IsDeleted && !c.Post.User.IsDeleted);
        }
    }
}
