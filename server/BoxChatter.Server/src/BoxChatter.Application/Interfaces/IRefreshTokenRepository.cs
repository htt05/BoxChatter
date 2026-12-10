using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines data access operations specific to <see cref="RefreshToken"/> entities.
    /// </summary>
    public interface IRefreshTokenRepository : IGenericRepository<RefreshToken>
    {
        /// <summary>
        /// Retrieves a refresh token (including its owning user) by its SHA-256 hash.
        /// </summary>
        /// <param name="tokenHash">The SHA-256 hex hash of the refresh token.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The matching refresh token if found; otherwise, <c>null</c>.</returns>
        Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

        /// <summary>
        /// Revokes all active (non-revoked) refresh tokens belonging to the specified user.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task RevokeAllUserTokensAsync(Guid userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes expired or old revoked refresh tokens created before the specified UTC cutoff.
        /// </summary>
        /// <param name="cutoffUtc">The UTC timestamp threshold for purging old tokens.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The number of deleted token records.</returns>
        Task<int> DeleteExpiredOrOldRevokedTokensAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default);
    }
}
