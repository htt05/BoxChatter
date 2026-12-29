using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Repository implementation for <see cref="Post"/>, <see cref="PostMedia"/>, and <see cref="PostLike"/> queries.
    /// </summary>
    public class PostRepository : GenericRepository<Post>, IPostRepository
    {
        private readonly AppDbContext _dbContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="PostRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public PostRepository(AppDbContext dbContext)
            : base(dbContext)
        {
            _dbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<CursorPagedResponse<PostResponse>> GetFeedAsync(
            Guid viewerId,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var friendIdsQuery = _dbContext.Friendships
                .Where(f => f.Status == FriendshipStatus.Accepted
                    && (f.RequesterId == viewerId || f.AddresseeId == viewerId))
                .Select(f => f.RequesterId == viewerId ? f.AddresseeId : f.RequesterId);

            var blockedUserIdsQuery = _dbContext.Friendships
                .Where(f => f.Status == FriendshipStatus.Blocked
                    && (f.RequesterId == viewerId || f.AddresseeId == viewerId))
                .Select(f => f.RequesterId == viewerId ? f.AddresseeId : f.RequesterId);

            var query = _dbContext.Posts
                .AsNoTracking()
                .Where(p =>
                    !blockedUserIdsQuery.Contains(p.UserId) &&
                    (p.UserId == viewerId ||
                     (p.Privacy == PostPrivacy.Public && p.ExternalSource != null) ||
                     (friendIdsQuery.Contains(p.UserId)
                      && (p.Privacy == PostPrivacy.Public || p.Privacy == PostPrivacy.Friends))));

            query = ApplyDescendingCursor(query, cursorCreatedAt, cursorId);

            var rows = await ProjectPosts(
                    query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
                    viewerId)
                .Take(limit + 1)
                .ToListAsync(cancellationToken);

            return BuildCursorPage(rows, limit);
        }

        /// <inheritdoc />
        public async Task<CursorPagedResponse<PostResponse>> GetUserPostsAsync(
            Guid viewerId,
            Guid targetUserId,
            bool isSelf,
            bool isFriend,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var query = _dbContext.Posts
                .AsNoTracking()
                .Where(p => p.UserId == targetUserId);

            if (!isSelf)
            {
                query = isFriend
                    ? query.Where(p => p.Privacy == PostPrivacy.Public || p.Privacy == PostPrivacy.Friends)
                    : query.Where(p => p.Privacy == PostPrivacy.Public);
            }

            query = ApplyDescendingCursor(query, cursorCreatedAt, cursorId);

            var rows = await ProjectPosts(
                    query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
                    viewerId)
                .Take(limit + 1)
                .ToListAsync(cancellationToken);

            return BuildCursorPage(rows, limit);
        }

        /// <inheritdoc />
        public async Task<PostResponse?> GetPostResponseByIdAsync(
            Guid postId,
            Guid viewerId,
            CancellationToken cancellationToken = default)
        {
            return await ProjectPosts(
                    _dbContext.Posts.AsNoTracking().Where(p => p.Id == postId),
                    viewerId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<Post?> GetByIdWithMediaAsync(Guid postId, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Posts
                .Include(p => p.MediaItems)
                .FirstOrDefaultAsync(p => p.Id == postId, cancellationToken);
        }

        /// <inheritdoc />
        public void RemoveMediaItems(IEnumerable<PostMedia> mediaItems)
        {
            _dbContext.PostMedia.RemoveRange(mediaItems);
        }

        /// <inheritdoc />
        public async Task<PostLikeResponse> ToggleLikeAsync(
            Guid postId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            var existing = await _dbContext.PostLikes
                .FirstOrDefaultAsync(pl => pl.PostId == postId && pl.UserId == userId, cancellationToken);

            bool isLiked;
            if (existing is not null)
            {
                _dbContext.PostLikes.Remove(existing);
                isLiked = false;
            }
            else
            {
                await _dbContext.PostLikes.AddAsync(
                    new PostLike
                    {
                        PostId = postId,
                        UserId = userId,
                        CreatedAt = DateTime.UtcNow
                    },
                    cancellationToken);
                isLiked = true;
            }

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Concurrent double-click: resolve actual persisted state idempotently
                _dbContext.ChangeTracker.Clear();
                isLiked = await _dbContext.PostLikes
                    .AsNoTracking()
                    .AnyAsync(pl => pl.PostId == postId && pl.UserId == userId, cancellationToken);
            }

            var likesCount = await _dbContext.PostLikes
                .AsNoTracking()
                .CountAsync(pl => pl.PostId == postId, cancellationToken);

            return new PostLikeResponse
            {
                IsLiked = isLiked,
                LikesCount = likesCount
            };
        }

        /// <inheritdoc />
        public async Task<HashSet<string>> GetExistingExternalPostIdsAsync(
            string externalSource,
            IEnumerable<string> externalPostIds,
            CancellationToken cancellationToken = default)
        {
            var candidateIds = externalPostIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (candidateIds.Count == 0)
            {
                return new HashSet<string>(StringComparer.Ordinal);
            }

            var existingIds = await _dbContext.Posts
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(p => p.ExternalSource == externalSource
                    && p.ExternalPostId != null
                    && candidateIds.Contains(p.ExternalPostId))
                .Select(p => p.ExternalPostId!)
                .ToListAsync(cancellationToken);

            return existingIds.ToHashSet(StringComparer.Ordinal);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Post>> GetExpiredExternalPostsAsync(
            string externalSource,
            DateTime cutoffUtc,
            int batchSize,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Posts
                .IgnoreQueryFilters()
                .Include(p => p.MediaItems)
                .Include(p => p.Likes)
                .Include(p => p.Comments)
                .Where(p => p.ExternalSource == externalSource && p.CreatedAt < cutoffUtc)
                .OrderBy(p => p.CreatedAt)
                .Take(Math.Clamp(batchSize, 1, 200))
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc />
        public void RemovePostsHard(IEnumerable<Post> posts)
        {
            foreach (var post in posts)
            {
                if (post.MediaItems.Count > 0)
                {
                    _dbContext.PostMedia.RemoveRange(post.MediaItems);
                }
                if (post.Likes.Count > 0)
                {
                    _dbContext.PostLikes.RemoveRange(post.Likes);
                }
                if (post.Comments.Count > 0)
                {
                    _dbContext.Comments.RemoveRange(post.Comments);
                }
            }

            _dbContext.Posts.RemoveRange(posts);
        }

        private static IQueryable<Post> ApplyDescendingCursor(
            IQueryable<Post> query,
            DateTime? cursorCreatedAt,
            Guid? cursorId)
        {
            if (cursorCreatedAt.HasValue && cursorId.HasValue)
            {
                var cursorTime = cursorCreatedAt.Value;
                var cursorPostId = cursorId.Value;
                query = query.Where(p =>
                    p.CreatedAt < cursorTime ||
                    (p.CreatedAt == cursorTime && p.Id.CompareTo(cursorPostId) < 0));
            }

            return query;
        }

        private static IQueryable<PostResponse> ProjectPosts(IQueryable<Post> query, Guid viewerId)
        {
            return query.Select(p => new PostResponse
            {
                Id = p.Id,
                Author = new PostAuthorResponse
                {
                    Id = p.User.Id,
                    Username = p.User.Username,
                    FullName = p.User.FullName,
                    AvatarUrl = p.User.AvatarUrl,
                    IsOnline = p.User.IsOnline
                },
                Content = p.Content,
                Privacy = p.Privacy,
                MediaItems = p.MediaItems
                    .OrderBy(m => m.SortOrder)
                    .Select(m => new PostMediaResponse
                    {
                        Id = m.Id,
                        Url = m.Url,
                        PublicId = m.PublicId,
                        MediaType = m.MediaType,
                        Width = m.Width,
                        Height = m.Height,
                        SortOrder = m.SortOrder
                    })
                    .ToList(),
                LikesCount = p.Likes.Count,
                CommentsCount = p.Comments.Count,
                IsLiked = p.Likes.Any(l => l.UserId == viewerId),
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                ExternalSource = p.ExternalSource,
                ExternalSourceName = p.ExternalSourceName,
                ExternalUrl = p.ExternalUrl
            });
        }

        private static CursorPagedResponse<PostResponse> BuildCursorPage(
            List<PostResponse> rows,
            int limit)
        {
            var hasMore = rows.Count > limit;
            var items = hasMore ? rows.Take(limit).ToList() : rows;
            var nextCursor = hasMore && items.Count > 0
                ? CursorHelper.Encode(items[^1].CreatedAt, items[^1].Id)
                : null;

            return new CursorPagedResponse<PostResponse>
            {
                Items = items,
                NextCursor = nextCursor,
                HasMore = hasMore
            };
        }
    }
}
