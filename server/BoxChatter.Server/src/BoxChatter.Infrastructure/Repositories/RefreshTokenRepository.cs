using BoxChatter.Application.Interfaces;
using BoxChatter.Domain.Entities;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Entity Framework Core repository implementation for <see cref="RefreshToken"/> entities.
    /// </summary>
    public class RefreshTokenRepository : GenericRepository<RefreshToken>, IRefreshTokenRepository
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RefreshTokenRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public RefreshTokenRepository(AppDbContext dbContext)
            : base(dbContext)
        {
        }

        /// <inheritdoc />
        public async Task<RefreshToken?> GetByTokenHashAsync(
            string tokenHash,
            CancellationToken cancellationToken = default)
        {
            return await DbSet
                .Include(rt => rt.User)
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);
        }

        /// <inheritdoc />
        public async Task RevokeAllUserTokensAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            var activeTokens = await DbSet
                .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
                .ToListAsync(cancellationToken);

            var now = DateTime.UtcNow;

            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;
            }
        }

        /// <inheritdoc />
        public async Task<int> DeleteExpiredOrOldRevokedTokensAsync(
            DateTime cutoffUtc,
            CancellationToken cancellationToken = default)
        {
            return await DbSet
                .IgnoreQueryFilters()
                .Where(rt => rt.ExpiresAt < cutoffUtc || (rt.RevokedAt != null && rt.RevokedAt < cutoffUtc))
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}
