using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Repository interface for managing <see cref="UserPushSubscription"/> persistence.
    /// </summary>
    public interface IUserPushSubscriptionRepository : IGenericRepository<UserPushSubscription>
    {
        /// <summary>
        /// Retrieves all active push subscriptions belonging to the specified recipient user identifiers.
        /// </summary>
        /// <param name="userIds">The target recipient user identifiers.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of matching push subscriptions.</returns>
        Task<IReadOnlyList<UserPushSubscription>> GetByUserIdsAsync(
            IReadOnlyCollection<Guid> userIds,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a push subscription by its SHA-256 endpoint hash, ignoring soft-delete filters.
        /// </summary>
        /// <param name="endpointHash">The lowercase SHA-256 hex digest of the endpoint.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The matching subscription if found; otherwise <c>null</c>.</returns>
        Task<UserPushSubscription?> GetByEndpointHashAsync(
            string endpointHash,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates or updates a push subscription keyed by <paramref name="endpointHash"/>, reassigning ownership to <paramref name="userId"/>.
        /// </summary>
        /// <param name="userId">The authenticated owner user identifier.</param>
        /// <param name="endpoint">The push service endpoint URL.</param>
        /// <param name="endpointHash">The SHA-256 hex digest of <paramref name="endpoint"/>.</param>
        /// <param name="p256dh">The client P-256 ECDH public key.</param>
        /// <param name="auth">The client authentication secret.</param>
        /// <param name="userAgent">Optional truncated browser User-Agent string.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The persisted push subscription entity.</returns>
        Task<UserPushSubscription> UpsertAsync(
            Guid userId,
            string endpoint,
            string endpointHash,
            string p256dh,
            string auth,
            string? userAgent,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes the subscription matching both <paramref name="userId"/> and <paramref name="endpointHash"/>.
        /// </summary>
        /// <param name="userId">The authenticated owner user identifier.</param>
        /// <param name="endpointHash">The SHA-256 hex digest of the endpoint.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns><c>true</c> if a subscription was deleted; otherwise <c>false</c>.</returns>
        Task<bool> RemoveByUserAndEndpointHashAsync(
            Guid userId,
            string endpointHash,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes expired or revoked push subscriptions by their endpoint hashes.
        /// </summary>
        /// <param name="endpointHashes">The endpoint hashes to delete.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task RemoveByEndpointHashesAsync(
            IReadOnlyCollection<string> endpointHashes,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates <see cref="UserPushSubscription.LastUsedAt"/> for successfully delivered subscriptions when outside the throttle window.
        /// </summary>
        /// <param name="subscriptionIds">The identifiers of successfully pushed subscriptions.</param>
        /// <param name="utcNow">The current UTC timestamp.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task TouchLastUsedAtAsync(
            IReadOnlyCollection<Guid> subscriptionIds,
            DateTime utcNow,
            CancellationToken cancellationToken = default);
    }
}
