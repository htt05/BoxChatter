using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;

namespace BoxChatter.Application.Services
{
    /// <summary>
    /// Implements 2-level post comments and replies with visibility and ownership enforcement.
    /// </summary>
    public class CommentService : ICommentService
    {
        private const int DefaultPageSize = 15;
        private const int MaxPageSize = 30;

        private readonly ICommentRepository _commentRepository;
        private readonly IPostRepository _postRepository;
        private readonly IFriendshipRepository _friendshipRepository;
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;

        /// <summary>
        /// Initializes a new instance of the <see cref="CommentService"/> class.
        /// </summary>
        public CommentService(
            ICommentRepository commentRepository,
            IPostRepository postRepository,
            IFriendshipRepository friendshipRepository,
            INotificationService notificationService,
            IUnitOfWork unitOfWork)
        {
            _commentRepository = commentRepository;
            _postRepository = postRepository;
            _friendshipRepository = friendshipRepository;
            _notificationService = notificationService;
            _unitOfWork = unitOfWork;
        }

        /// <inheritdoc />
        public async Task<CursorPagedResponse<CommentResponse>> GetCommentsAsync(
            Guid currentUserId,
            Guid postId,
            Guid? parentId,
            string? cursor,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var post = await _postRepository.GetByIdAsync(postId, cancellationToken);
            if (post is null)
            {
                throw new AppException("Post not found.", 404);
            }

            await EnsureViewerCanAccessPostAsync(currentUserId, post.UserId, post.Privacy, cancellationToken);

            var normalizedLimit = limit <= 0 ? DefaultPageSize : Math.Min(limit, MaxPageSize);
            DateTime? cursorCreatedAt = null;
            Guid? cursorId = null;

            if (!string.IsNullOrWhiteSpace(cursor))
            {
                var decoded = CursorHelper.Decode(cursor);
                cursorCreatedAt = decoded.CreatedAtUtc;
                cursorId = decoded.Id;
            }

            if (parentId.HasValue)
            {
                return await _commentRepository.GetRepliesAsync(
                    postId,
                    parentId.Value,
                    cursorCreatedAt,
                    cursorId,
                    normalizedLimit,
                    cancellationToken);
            }

            return await _commentRepository.GetRootCommentsAsync(
                postId,
                cursorCreatedAt,
                cursorId,
                normalizedLimit,
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task<CommentResponse> CreateCommentAsync(
            Guid currentUserId,
            Guid postId,
            CreateCommentRequest request,
            CancellationToken cancellationToken = default)
        {
            var post = await _postRepository.GetByIdAsync(postId, cancellationToken);
            if (post is null)
            {
                throw new AppException("Post not found.", 404);
            }

            await EnsureViewerCanAccessPostAsync(currentUserId, post.UserId, post.Privacy, cancellationToken);

            Comment? parent = null;
            Guid? resolvedParentId = null;
            if (request.ParentCommentId.HasValue)
            {
                parent = await _commentRepository.GetByIdAsync(request.ParentCommentId.Value, cancellationToken);
                if (parent is null || parent.PostId != postId)
                {
                    throw new AppException("Parent comment not found.", 404);
                }

                // Enforce 2-level hierarchy: flatten level-3 replies to the root parent comment
                resolvedParentId = parent.ParentCommentId ?? parent.Id;
            }

            var commentId = UuidGenerator.NewUuidV7();
            var comment = new Comment
            {
                Id = commentId,
                PostId = postId,
                UserId = currentUserId,
                ParentCommentId = resolvedParentId,
                Content = request.Content.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            await _commentRepository.AddAsync(comment, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (parent is null)
            {
                await _notificationService.CreateAndNotifyAsync(
                    post.UserId,
                    currentUserId,
                    NotificationType.Comment,
                    postId,
                    commentId,
                    cancellationToken);
            }
            else
            {
                await _notificationService.CreateAndNotifyAsync(
                    parent.UserId,
                    currentUserId,
                    NotificationType.CommentReply,
                    postId,
                    commentId,
                    cancellationToken);

                if (post.UserId != currentUserId && post.UserId != parent.UserId)
                {
                    await _notificationService.CreateAndNotifyAsync(
                        post.UserId,
                        currentUserId,
                        NotificationType.Comment,
                        postId,
                        commentId,
                        cancellationToken);
                }
            }

            var created = await _commentRepository.GetCommentResponseByIdAsync(commentId, cancellationToken);
            return created ?? throw new AppException("Failed to load created comment.", 500);
        }

        /// <inheritdoc />
        public async Task<CommentResponse> UpdateCommentAsync(
            Guid currentUserId,
            Guid commentId,
            UpdateCommentRequest request,
            CancellationToken cancellationToken = default)
        {
            var comment = await _commentRepository.GetByIdWithPostAsync(commentId, cancellationToken);
            if (comment is null)
            {
                throw new AppException("Comment not found.", 404);
            }

            if (comment.UserId != currentUserId)
            {
                throw new AppException("You do not have permission to edit this comment.", 403);
            }

            comment.Content = request.Content.Trim();
            comment.UpdatedAt = DateTime.UtcNow;

            _commentRepository.Update(comment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var updated = await _commentRepository.GetCommentResponseByIdAsync(commentId, cancellationToken);
            return updated ?? throw new AppException("Failed to load updated comment.", 500);
        }

        /// <inheritdoc />
        public async Task DeleteCommentAsync(
            Guid currentUserId,
            Guid commentId,
            CancellationToken cancellationToken = default)
        {
            var comment = await _commentRepository.GetByIdWithPostAsync(commentId, cancellationToken);
            if (comment is null)
            {
                throw new AppException("Comment not found.", 404);
            }

            var isCommentAuthor = comment.UserId == currentUserId;
            var isPostAuthor = comment.Post.UserId == currentUserId;

            if (!isCommentAuthor && !isPostAuthor)
            {
                throw new AppException("You do not have permission to delete this comment.", 403);
            }

            var deletedAt = DateTime.UtcNow;
            comment.IsDeleted = true;
            comment.DeletedAt = deletedAt;
            _commentRepository.Update(comment);

            if (comment.ParentCommentId is null)
            {
                await _commentRepository.SoftDeleteRepliesAsync(comment.Id, deletedAt, cancellationToken);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        private async Task EnsureViewerCanAccessPostAsync(
            Guid viewerId,
            Guid authorId,
            PostPrivacy privacy,
            CancellationToken cancellationToken)
        {
            if (viewerId == authorId)
            {
                return;
            }

            var friendship = await _friendshipRepository.GetBetweenUsersAsync(
                viewerId,
                authorId,
                cancellationToken);

            if (friendship is not null && friendship.Status == FriendshipStatus.Blocked)
            {
                throw new AppException("Post not found.", 404);
            }

            if (privacy == PostPrivacy.OnlyMe)
            {
                throw new AppException("You do not have permission to view this post.", 403);
            }

            if (privacy == PostPrivacy.Friends
                && (friendship is null || friendship.Status != FriendshipStatus.Accepted))
            {
                throw new AppException("You do not have permission to view this post.", 403);
            }
        }
    }
}
