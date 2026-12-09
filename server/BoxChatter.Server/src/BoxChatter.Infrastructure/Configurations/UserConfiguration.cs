using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="User"/> entity.
    /// </summary>
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("Users");

            builder.HasKey(u => u.Id);
            builder.Property(u => u.Id).ValueGeneratedNever();

            builder.Property(u => u.Username)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(u => u.PasswordHash)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(u => u.AvatarUrl)
                .HasMaxLength(500);

            builder.Property(u => u.AvatarPublicId)
                .HasMaxLength(255);

            builder.Property(u => u.CoverUrl)
                .HasMaxLength(500);

            builder.Property(u => u.CoverPublicId)
                .HasMaxLength(255);

            builder.Property(u => u.Bio)
                .HasMaxLength(500);

            builder.Property(u => u.IsOnline)
                .HasDefaultValue(false);

            builder.Property(u => u.IsBot)
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(u => u.LastSeen)
                .HasColumnType("datetime(6)");

            builder.Property(u => u.IsDeleted)
                .HasDefaultValue(false);

            builder.Property(u => u.DeletedAt)
                .HasColumnType("datetime(6)");

            builder.Property(u => u.CreatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.HasIndex(u => u.Username)
                .IsUnique()
                .HasDatabaseName("IX_Users_Username");

            builder.HasIndex(u => u.Email)
                .IsUnique()
                .HasDatabaseName("IX_Users_Email");

            builder.HasQueryFilter(u => !u.IsDeleted);
        }
    }
}
