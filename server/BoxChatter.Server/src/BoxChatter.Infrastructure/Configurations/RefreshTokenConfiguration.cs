using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BoxChatter.Infrastructure.Configurations
{
    /// <summary>
    /// Entity Framework Core configuration for the <see cref="RefreshToken"/> entity.
    /// </summary>
    public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.ToTable("RefreshTokens");

            builder.HasKey(rt => rt.Id);
            builder.Property(rt => rt.Id).ValueGeneratedNever();

            builder.Property(rt => rt.TokenHash)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(rt => rt.ExpiresAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.Property(rt => rt.RevokedAt)
                .HasColumnType("datetime(6)");

            builder.Property(rt => rt.ReplacedByTokenHash)
                .HasMaxLength(255);

            builder.Property(rt => rt.CreatedByIp)
                .HasMaxLength(50);

            builder.Property(rt => rt.CreatedAt)
                .HasColumnType("datetime(6)")
                .IsRequired();

            builder.HasOne(rt => rt.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(rt => rt.TokenHash)
                .IsUnique()
                .HasDatabaseName("IX_RefreshTokens_TokenHash");

            builder.HasIndex(rt => new { rt.UserId, rt.RevokedAt })
                .HasDatabaseName("IX_RefreshTokens_UserId_RevokedAt");

            builder.HasQueryFilter(rt => !rt.User.IsDeleted);
        }
    }
}
