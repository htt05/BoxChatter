using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Entity Framework Core repository implementation for <see cref="Friendship"/> entities and friend graph queries.
    /// </summary>
    public class FriendshipRepository : GenericRepository<Friendship>, IFriendshipRepository
    {
        private readonly AppDbContext _appDbContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="FriendshipRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public FriendshipRepository(AppDbContext dbContext)
            : base(dbContext)
        {
            _appDbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<Friendship?> GetBetweenUsersAsync(
            Guid userAId,
            Guid userBId,
            CancellationToken cancellationToken = default)
        {
            return await DbSet.FirstOrDefaultAsync(
                f => (f.RequesterId == userAId && f.AddresseeId == userBId)
                    || (f.RequesterId == userBId && f.AddresseeId == userAId),
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Friendship>> GetBetweenUserAndTargetsAsync(
            Guid currentUserId,
            IReadOnlyCollection<Guid> targetUserIds,
            CancellationToken cancellationToken = default)
        {
            if (targetUserIds.Count == 0)
            {
                return Array.Empty<Friendship>();
            }

            return await DbSet
                .AsNoTracking()
                .Where(f => (f.RequesterId == currentUserId && targetUserIds.Contains(f.AddresseeId))
                    || (f.AddresseeId == currentUserId && targetUserIds.Contains(f.RequesterId)))
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Friendship>> GetAcceptedFriendshipsAsync(
            Guid userId,
            string? searchQuery = null,
            CancellationToken cancellationToken = default)
        {
            var query = DbSet
                .AsNoTracking()
                .Include(f => f.Requester)
                .Include(f => f.Addressee)
                .Where(f => f.Status == FriendshipStatus.Accepted
                    && (f.RequesterId == userId || f.AddresseeId == userId));

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                var trimmedQuery = searchQuery.Trim();

                if (_appDbContext.Database.IsRelational())
                {
                    var pattern = LikePatternHelper.BuildContainsPattern(trimmedQuery);

                    query = query.Where(f =>
                        (f.RequesterId == userId
                            && (EF.Functions.Like(f.Addressee.FullName, pattern, LikePatternHelper.EscapeCharacter)
                                || EF.Functions.Like(f.Addressee.Username, pattern, LikePatternHelper.EscapeCharacter)))
                        || (f.AddresseeId == userId
                            && (EF.Functions.Like(f.Requester.FullName, pattern, LikePatternHelper.EscapeCharacter)
                                || EF.Functions.Like(f.Requester.Username, pattern, LikePatternHelper.EscapeCharacter))));
                }
                else
                {
                    query = query.Where(f =>
                        (f.RequesterId == userId
                            && (f.Addressee.FullName.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase)
                                || f.Addressee.Username.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase)))
                        || (f.AddresseeId == userId
                            && (f.Requester.FullName.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase)
                                || f.Requester.Username.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase))));
                }
            }

            var friendships = await query.ToListAsync(cancellationToken);

            return friendships
                .OrderByDescending(f => (f.RequesterId == userId ? f.Addressee : f.Requester).IsOnline)
                .ThenBy(f => (f.RequesterId == userId ? f.Addressee : f.Requester).FullName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Friendship>> GetPendingRequestsAsync(
            Guid userId,
            bool received,
            CancellationToken cancellationToken = default)
        {
            var query = DbSet
                .AsNoTracking()
                .Include(f => f.Requester)
                .Include(f => f.Addressee)
                .Where(f => f.Status == FriendshipStatus.Pending);

            query = received
                ? query.Where(f => f.AddresseeId == userId)
                : query.Where(f => f.RequesterId == userId);

            return await query
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Friendship>> GetBlockedFriendshipsAsync(
            Guid blockerId,
            CancellationToken cancellationToken = default)
        {
            return await DbSet
                .AsNoTracking()
                .Include(f => f.Addressee)
                .Where(f => f.RequesterId == blockerId && f.Status == FriendshipStatus.Blocked)
                .OrderByDescending(f => f.UpdatedAt)
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<int> GetFriendsCountAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return await DbSet
                .AsNoTracking()
                .CountAsync(
                    f => f.Status == FriendshipStatus.Accepted
                        && (f.RequesterId == userId || f.AddresseeId == userId),
                    cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyDictionary<Guid, int>> GetMutualFriendCountsAsync(
            Guid currentUserId,
            IReadOnlyCollection<Guid> targetUserIds,
            CancellationToken cancellationToken = default)
        {
            if (targetUserIds.Count == 0)
            {
                return new Dictionary<Guid, int>();
            }

            var myFriendIds = await GetAcceptedFriendIdsAsync(currentUserId, cancellationToken);
            if (myFriendIds.Count == 0)
            {
                return targetUserIds.Distinct().ToDictionary(id => id, _ => 0);
            }

            var targetSet = targetUserIds.ToHashSet();
            var myFriendSet = myFriendIds.ToHashSet();

            var pairs = await DbSet
                .AsNoTracking()
                .Where(f => f.Status == FriendshipStatus.Accepted
                    && ((targetSet.Contains(f.RequesterId) && myFriendSet.Contains(f.AddresseeId))
                        || (targetSet.Contains(f.AddresseeId) && myFriendSet.Contains(f.RequesterId))))
                .Select(f => new { f.RequesterId, f.AddresseeId })
                .ToListAsync(cancellationToken);

            var counts = targetSet.ToDictionary(id => id, _ => 0);
            foreach (var pair in pairs)
            {
                if (targetSet.Contains(pair.RequesterId) && myFriendSet.Contains(pair.AddresseeId) && pair.RequesterId != pair.AddresseeId)
                {
                    counts[pair.RequesterId]++;
                }

                if (targetSet.Contains(pair.AddresseeId) && myFriendSet.Contains(pair.RequesterId) && pair.AddresseeId != pair.RequesterId)
                {
                    counts[pair.AddresseeId]++;
                }
            }

            return counts;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<FriendSuggestionItemResponse>> GetSuggestedUsersAsync(
            Guid currentUserId,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var candidatePoolSize = Math.Clamp(limit * 4, 24, 120);

            var candidates = await _appDbContext.Users
                .AsNoTracking()
                .Where(u => u.Id != currentUserId && !u.IsBot)
                .Where(u => !DbSet.Any(f =>
                    (f.RequesterId == currentUserId && f.AddresseeId == u.Id)
                    || (f.RequesterId == u.Id && f.AddresseeId == currentUserId)))
                .OrderByDescending(u => u.CreatedAt)
                .Take(candidatePoolSize)
                .ToListAsync(cancellationToken);

            if (candidates.Count == 0)
            {
                return Array.Empty<FriendSuggestionItemResponse>();
            }

            var candidateIds = candidates.Select(u => u.Id).ToList();
            var mutualCounts = await GetMutualFriendCountsAsync(currentUserId, candidateIds, cancellationToken);

            return candidates
                .Select(u => new FriendSuggestionItemResponse
                {
                    Id = u.Id,
                    Username = u.Username,
                    FullName = u.FullName,
                    AvatarUrl = u.AvatarUrl,
                    Bio = u.Bio,
                    MutualFriendsCount = mutualCounts.GetValueOrDefault(u.Id, 0)
                })
                .OrderByDescending(s => s.MutualFriendsCount)
                .ThenBy(s => s.FullName, StringComparer.OrdinalIgnoreCase)
                .Take(limit)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<List<Guid>> GetAcceptedFriendIdsAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return await DbSet
                .AsNoTracking()
                .Where(f => f.Status == FriendshipStatus.Accepted
                    && (f.RequesterId == userId || f.AddresseeId == userId))
                .Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId)
                .ToListAsync(cancellationToken);
        }
    }
}
