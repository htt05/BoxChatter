using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Domain.Entities;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Repository implementation for <see cref="UserPushSubscription"/> persistence and lifecycle management.
    /// </summary>
    public class UserPushSubscriptionRepository : GenericRepository<UserPushSubscription>, IUserPushSubscriptionRepository
    {
        private static readonly TimeSpan _lastUsedThrottleWindow = TimeSpan.FromHours(1);
        private readonly AppDbContext _dbContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserPushSubscriptionRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public UserPushSubscriptionRepository(AppDbContext dbContext)
            : base(dbContext)
        {
            _dbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<UserPushSubscription>> GetByUserIdsAsync(
            IReadOnlyCollection<Guid> userIds,
            CancellationToken cancellationToken = default)
        {
            if (userIds.Count == 0)
            {
                return [];
            }

            return await _dbContext.UserPushSubscriptions
                .AsNoTracking()
                .Where(s => userIds.Contains(s.UserId))
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<UserPushSubscription?> GetByEndpointHashAsync(
            string endpointHash,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.UserPushSubscriptions
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.EndpointHash == endpointHash, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<UserPushSubscription> UpsertAsync(
            Guid userId,
            string endpoint,
            string endpointHash,
            string p256dh,
            string auth,
            string? userAgent,
            CancellationToken cancellationToken = default)
        {
            var normalizedEndpoint = endpoint.Trim();
            var normalizedUserAgent = TruncateUserAgent(userAgent);
            var now = DateTime.UtcNow;

            var existing = await GetByEndpointHashAsync(endpointHash, cancellationToken);
            if (existing is not null)
            {
                ApplyUpdate(existing, userId, normalizedEndpoint, p256dh.Trim(), auth.Trim(), normalizedUserAgent, now);
                await _dbContext.SaveChangesAsync(cancellationToken);
                return existing;
            }

            var entity = new UserPushSubscription
            {
                Id = UuidGenerator.NewUuidV7(),
                UserId = userId,
                Endpoint = normalizedEndpoint,
                EndpointHash = endpointHash,
                P256dh = p256dh.Trim(),
                Auth = auth.Trim(),
                UserAgent = normalizedUserAgent,
                CreatedAt = now,
                UpdatedAt = now
            };

            await _dbContext.UserPushSubscriptions.AddAsync(entity, cancellationToken);

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
                return entity;
            }
            catch (DbUpdateException)
            {
                // Handle concurrent upsert race condition on unique EndpointHash index.
                _dbContext.Entry(entity).State = EntityState.Detached;
                var racedExisting = await GetByEndpointHashAsync(endpointHash, cancellationToken);
                if (racedExisting is null)
                {
                    throw;
                }

                ApplyUpdate(racedExisting, userId, normalizedEndpoint, p256dh.Trim(), auth.Trim(), normalizedUserAgent, now);
                await _dbContext.SaveChangesAsync(cancellationToken);
                return racedExisting;
            }
        }

        /// <inheritdoc />
        public async Task<bool> RemoveByUserAndEndpointHashAsync(
            Guid userId,
            string endpointHash,
            CancellationToken cancellationToken = default)
        {
            var subscription = await _dbContext.UserPushSubscriptions
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    s => s.UserId == userId && s.EndpointHash == endpointHash,
                    cancellationToken);

            if (subscription is null)
            {
                return false;
            }

            _dbContext.UserPushSubscriptions.Remove(subscription);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }

        /// <inheritdoc />
        public async Task RemoveByEndpointHashesAsync(
            IReadOnlyCollection<string> endpointHashes,
            CancellationToken cancellationToken = default)
        {
            if (endpointHashes.Count == 0)
            {
                return;
            }

            var stale = await _dbContext.UserPushSubscriptions
                .IgnoreQueryFilters()
                .Where(s => endpointHashes.Contains(s.EndpointHash))
                .ToListAsync(cancellationToken);

            if (stale.Count == 0)
            {
                return;
            }

            _dbContext.UserPushSubscriptions.RemoveRange(stale);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task TouchLastUsedAtAsync(
            IReadOnlyCollection<Guid> subscriptionIds,
            DateTime utcNow,
            CancellationToken cancellationToken = default)
        {
            if (subscriptionIds.Count == 0)
            {
                return;
            }

            var throttleCutoff = utcNow.Subtract(_lastUsedThrottleWindow);
            var candidates = await _dbContext.UserPushSubscriptions
                .IgnoreQueryFilters()
                .Where(s => subscriptionIds.Contains(s.Id)
                    && (s.LastUsedAt == null || s.LastUsedAt < throttleCutoff))
                .ToListAsync(cancellationToken);

            if (candidates.Count == 0)
            {
                return;
            }

            foreach (var sub in candidates)
            {
                sub.LastUsedAt = utcNow;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        private static void ApplyUpdate(
            UserPushSubscription target,
            Guid userId,
            string endpoint,
            string p256dh,
            string auth,
            string? userAgent,
            DateTime utcNow)
        {
            target.UserId = userId;
            target.Endpoint = endpoint;
            target.P256dh = p256dh;
            target.Auth = auth;
            target.UserAgent = userAgent;
            target.UpdatedAt = utcNow;
        }

        private static string? TruncateUserAgent(string? userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return null;
            }

            var trimmed = userAgent.Trim();
            return trimmed.Length <= 256 ? trimmed : trimmed[..256];
        }
    }
}
