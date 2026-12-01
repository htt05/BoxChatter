using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Repository implementation for <see cref="Comment"/> queries and 2-level thread operations.
    /// </summary>
    public class CommentRepository : GenericRepository<Comment>, ICommentRepository
    {
        private const int PreviewRepliesLimit = 3;
        private readonly AppDbContext _dbContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="CommentRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public CommentRepository(AppDbContext dbContext)
            : base(dbContext)
        {
            _dbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<CursorPagedResponse<CommentResponse>> GetRootCommentsAsync(
            Guid postId,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var query = _dbContext.Comments
                .AsNoTracking()
                .Where(c => c.PostId == postId && c.ParentCommentId == null);

            query = ApplyAscendingCursor(query, cursorCreatedAt, cursorId);

            var rows = await query
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .Select(c => new CommentResponse
                {
                    Id = c.Id,
                    PostId = c.PostId,
                    ParentCommentId = c.ParentCommentId,
                    Author = new PostAuthorResponse
                    {
                        Id = c.User.Id,
                        Username = c.User.Username,
                        FullName = c.User.FullName,
                        AvatarUrl = c.User.AvatarUrl,
                        IsOnline = c.User.IsOnline
                    },
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt,
                    RepliesCount = c.Replies.Count,
                    Replies = c.Replies
                        .OrderBy(r => r.CreatedAt)
                        .ThenBy(r => r.Id)
                        .Take(PreviewRepliesLimit)
                        .Select(r => new CommentResponse
                        {
                            Id = r.Id,
                            PostId = r.PostId,
                            ParentCommentId = r.ParentCommentId,
                            Author = new PostAuthorResponse
                            {
                                Id = r.User.Id,
                                Username = r.User.Username,
                                FullName = r.User.FullName,
                                AvatarUrl = r.User.AvatarUrl,
                                IsOnline = r.User.IsOnline
                            },
                            Content = r.Content,
                            CreatedAt = r.CreatedAt,
                            UpdatedAt = r.UpdatedAt,
                            RepliesCount = 0,
                            Replies = Array.Empty<CommentResponse>()
                        })
                        .ToList()
                })
                .Take(limit + 1)
                .ToListAsync(cancellationToken);

            return BuildCursorPage(rows, limit);
        }

        /// <inheritdoc />
        public async Task<CursorPagedResponse<CommentResponse>> GetRepliesAsync(
            Guid postId,
            Guid parentCommentId,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var query = _dbContext.Comments
                .AsNoTracking()
                .Where(c => c.PostId == postId && c.ParentCommentId == parentCommentId);

            query = ApplyAscendingCursor(query, cursorCreatedAt, cursorId);

            var rows = await query
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .Select(c => new CommentResponse
                {
                    Id = c.Id,
                    PostId = c.PostId,
                    ParentCommentId = c.ParentCommentId,
                    Author = new PostAuthorResponse
                    {
                        Id = c.User.Id,
                        Username = c.User.Username,
                        FullName = c.User.FullName,
                        AvatarUrl = c.User.AvatarUrl,
                        IsOnline = c.User.IsOnline
                    },
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt,
                    RepliesCount = 0,
                    Replies = Array.Empty<CommentResponse>()
                })
                .Take(limit + 1)
                .ToListAsync(cancellationToken);

            return BuildCursorPage(rows, limit);
        }

        /// <inheritdoc />
        public async Task<CommentResponse?> GetCommentResponseByIdAsync(
            Guid commentId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Comments
                .AsNoTracking()
                .Where(c => c.Id == commentId)
                .Select(c => new CommentResponse
                {
                    Id = c.Id,
                    PostId = c.PostId,
                    ParentCommentId = c.ParentCommentId,
                    Author = new PostAuthorResponse
                    {
                        Id = c.User.Id,
                        Username = c.User.Username,
                        FullName = c.User.FullName,
                        AvatarUrl = c.User.AvatarUrl,
                        IsOnline = c.User.IsOnline
                    },
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt,
                    RepliesCount = c.Replies.Count,
                    Replies = Array.Empty<CommentResponse>()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<Comment?> GetByIdWithPostAsync(
            Guid commentId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Comments
                .Include(c => c.Post)
                .FirstOrDefaultAsync(c => c.Id == commentId, cancellationToken);
        }

        /// <inheritdoc />
        public async Task SoftDeleteRepliesAsync(
            Guid parentCommentId,
            DateTime deletedAtUtc,
            CancellationToken cancellationToken = default)
        {
            var replies = await _dbContext.Comments
                .Where(c => c.ParentCommentId == parentCommentId)
                .ToListAsync(cancellationToken);

            foreach (var reply in replies)
            {
                reply.IsDeleted = true;
                reply.DeletedAt = deletedAtUtc;
            }
        }

        private static IQueryable<Comment> ApplyAscendingCursor(
            IQueryable<Comment> query,
            DateTime? cursorCreatedAt,
            Guid? cursorId)
        {
            if (cursorCreatedAt.HasValue && cursorId.HasValue)
            {
                var cursorTime = cursorCreatedAt.Value;
                var cursorCommentId = cursorId.Value;
                query = query.Where(c =>
                    c.CreatedAt > cursorTime ||
                    (c.CreatedAt == cursorTime && c.Id.CompareTo(cursorCommentId) > 0));
            }

            return query;
        }

        private static CursorPagedResponse<CommentResponse> BuildCursorPage(
            List<CommentResponse> rows,
            int limit)
        {
            var hasMore = rows.Count > limit;
            var items = hasMore ? rows.Take(limit).ToList() : rows;
            var nextCursor = hasMore && items.Count > 0
                ? CursorHelper.Encode(items[^1].CreatedAt, items[^1].Id)
                : null;

            return new CursorPagedResponse<CommentResponse>
            {
                Items = items,
                NextCursor = nextCursor,
                HasMore = hasMore
            };
        }
    }
}
