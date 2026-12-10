using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace BoxChatter.Application.Services
{
    /// <summary>
    /// Implements News Feed, profile wall, post CRUD, and idempotent like operations.
    /// </summary>
    public class PostService : IPostService
    {
        private const int DefaultPageSize = 10;
        private const int MaxPageSize = 30;

        private readonly IPostRepository _postRepository;
        private readonly IUserRepository _userRepository;
        private readonly IFriendshipRepository _friendshipRepository;
        private readonly IFileStorageService _fileStorageService;
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<PostService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="PostService"/> class.
        /// </summary>
        public PostService(
            IPostRepository postRepository,
            IUserRepository userRepository,
            IFriendshipRepository friendshipRepository,
            IFileStorageService fileStorageService,
            INotificationService notificationService,
            IUnitOfWork unitOfWork,
            ILogger<PostService> logger)
        {
            _postRepository = postRepository;
            _userRepository = userRepository;
            _friendshipRepository = friendshipRepository;
            _fileStorageService = fileStorageService;
            _notificationService = notificationService;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<CursorPagedResponse<PostResponse>> GetFeedAsync(
            Guid currentUserId,
            string? cursor,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var normalizedLimit = ClampLimit(limit);
            var (cursorCreatedAt, cursorId) = DecodeOptionalCursor(cursor);

            return await _postRepository.GetFeedAsync(
                currentUserId,
                cursorCreatedAt,
                cursorId,
                normalizedLimit,
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task<CursorPagedResponse<PostResponse>> GetUserPostsAsync(
            Guid currentUserId,
            Guid targetUserId,
            string? cursor,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var targetUser = await _userRepository.GetByIdAsync(targetUserId, cancellationToken);
            if (targetUser is null)
            {
                throw new AppException("User not found.", 404);
            }

            var isSelf = currentUserId == targetUserId;
            var isFriend = false;

            if (!isSelf)
            {
                var friendship = await _friendshipRepository.GetBetweenUsersAsync(
                    currentUserId,
                    targetUserId,
                    cancellationToken);

                if (friendship is not null)
                {
                    if (friendship.Status == FriendshipStatus.Blocked)
                    {
                        throw new AppException("User not found.", 404);
                    }

                    isFriend = friendship.Status == FriendshipStatus.Accepted;
                }
            }

            var normalizedLimit = ClampLimit(limit);
            var (cursorCreatedAt, cursorId) = DecodeOptionalCursor(cursor);

            return await _postRepository.GetUserPostsAsync(
                currentUserId,
                targetUserId,
                isSelf,
                isFriend,
                cursorCreatedAt,
                cursorId,
                normalizedLimit,
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task<PostResponse> GetPostByIdAsync(
            Guid currentUserId,
            Guid postId,
            CancellationToken cancellationToken = default)
        {
            var post = await _postRepository.GetPostResponseByIdAsync(postId, currentUserId, cancellationToken);
            if (post is null)
            {
                throw new AppException("Post not found.", 404);
            }

            await EnsureViewerCanAccessPostAsync(currentUserId, post.Author.Id, post.Privacy, cancellationToken);
            return post;
        }

        /// <inheritdoc />
        public async Task<PostResponse> CreatePostAsync(
            Guid currentUserId,
            CreatePostRequest request,
            CancellationToken cancellationToken = default)
        {
            var trimmedContent = NormalizeContent(request.Content);
            var mediaItems = request.MediaItems ?? new List<PostMediaItemRequest>();

            ValidatePostPayload(trimmedContent, mediaItems);

            foreach (var item in mediaItems)
            {
                MediaOwnershipHelper.ValidatePostMediaAsset(item.PublicId?.Trim(), item.Url?.Trim(), currentUserId);
            }

            var postId = UuidGenerator.NewUuidV7();
            var now = DateTime.UtcNow;

            var post = new Post
            {
                Id = postId,
                UserId = currentUserId,
                Content = trimmedContent,
                Privacy = request.Privacy,
                CreatedAt = now,
                MediaItems = mediaItems
                    .OrderBy(m => m.SortOrder)
                    .Select((m, index) => new PostMedia
                    {
                        Id = UuidGenerator.NewUuidV7(),
                        PostId = postId,
                        Url = m.Url.Trim(),
                        PublicId = NormalizeContent(m.PublicId),
                        MediaType = m.MediaType,
                        Width = m.Width,
                        Height = m.Height,
                        SortOrder = index
                    })
                    .ToList()
            };

            await _postRepository.AddAsync(post, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var created = await _postRepository.GetPostResponseByIdAsync(postId, currentUserId, cancellationToken);
            return created ?? throw new AppException("Failed to load created post.", 500);
        }

        /// <inheritdoc />
        public async Task<PostResponse> UpdatePostAsync(
            Guid currentUserId,
            Guid postId,
            UpdatePostRequest request,
            CancellationToken cancellationToken = default)
        {
            var post = await _postRepository.GetByIdWithMediaAsync(postId, cancellationToken);
            if (post is null)
            {
                throw new AppException("Post not found.", 404);
            }

            if (post.UserId != currentUserId)
            {
                throw new AppException("You do not have permission to edit this post.", 403);
            }

            var trimmedContent = NormalizeContent(request.Content);
            var requestedItems = request.MediaItems ?? new List<PostMediaItemRequest>();

            ValidatePostPayload(trimmedContent, requestedItems);

            var existingById = post.MediaItems.ToDictionary(m => m.Id);
            var existingPublicIds = post.MediaItems
                .Where(m => !string.IsNullOrWhiteSpace(m.PublicId))
                .Select(m => m.PublicId!)
                .ToHashSet(StringComparer.Ordinal);

            var retainedIds = new HashSet<Guid>();
            var newPublicIds = new HashSet<string>(StringComparer.Ordinal);
            var updatedMedia = new List<PostMedia>();

            var orderedRequested = requestedItems.OrderBy(m => m.SortOrder).ToList();
            for (var index = 0; index < orderedRequested.Count; index++)
            {
                var item = orderedRequested[index];
                var normalizedPublicId = NormalizeContent(item.PublicId);

                if (item.Id.HasValue && existingById.TryGetValue(item.Id.Value, out var existingMedia))
                {
                    retainedIds.Add(existingMedia.Id);
                    existingMedia.SortOrder = index;
                    if (!string.IsNullOrWhiteSpace(existingMedia.PublicId))
                    {
                        newPublicIds.Add(existingMedia.PublicId);
                    }
                }
                else
                {
                    var normalizedUrl = item.Url?.Trim() ?? string.Empty;
                    MediaOwnershipHelper.ValidatePostMediaAsset(normalizedPublicId, normalizedUrl, currentUserId);
                    if (!string.IsNullOrWhiteSpace(normalizedPublicId))
                    {
                        newPublicIds.Add(normalizedPublicId);
                    }

                    updatedMedia.Add(new PostMedia
                    {
                        Id = UuidGenerator.NewUuidV7(),
                        PostId = post.Id,
                        Url = normalizedUrl,
                        PublicId = normalizedPublicId,
                        MediaType = item.MediaType,
                        Width = item.Width,
                        Height = item.Height,
                        SortOrder = index
                    });
                }
            }

            var removedMedia = post.MediaItems.Where(m => !retainedIds.Contains(m.Id)).ToList();
            if (removedMedia.Count > 0)
            {
                _postRepository.RemoveMediaItems(removedMedia);
                foreach (var removed in removedMedia)
                {
                    post.MediaItems.Remove(removed);
                }
            }

            foreach (var added in updatedMedia)
            {
                post.MediaItems.Add(added);
            }

            post.Content = trimmedContent;
            post.Privacy = request.Privacy;
            post.UpdatedAt = DateTime.UtcNow;

            _postRepository.Update(post);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var deletedPublicIds = existingPublicIds
                .Where(id => !newPublicIds.Contains(id))
                .ToList();

            await TryDeleteAssetsAsync(currentUserId, deletedPublicIds, cancellationToken);

            var updated = await _postRepository.GetPostResponseByIdAsync(postId, currentUserId, cancellationToken);
            return updated ?? throw new AppException("Failed to load updated post.", 500);
        }

        /// <inheritdoc />
        public async Task DeletePostAsync(
            Guid currentUserId,
            Guid postId,
            CancellationToken cancellationToken = default)
        {
            var post = await _postRepository.GetByIdWithMediaAsync(postId, cancellationToken);
            if (post is null)
            {
                throw new AppException("Post not found.", 404);
            }

            if (post.UserId != currentUserId)
            {
                throw new AppException("You do not have permission to delete this post.", 403);
            }

            var publicIdsToDelete = post.MediaItems
                .Where(m => !string.IsNullOrWhiteSpace(m.PublicId))
                .Select(m => m.PublicId!)
                .Distinct(StringComparer.Ordinal)
                .ToList();

            post.IsDeleted = true;
            post.DeletedAt = DateTime.UtcNow;

            _postRepository.Update(post);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await TryDeleteAssetsAsync(currentUserId, publicIdsToDelete, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<PostLikeResponse> ToggleLikeAsync(
            Guid currentUserId,
            Guid postId,
            CancellationToken cancellationToken = default)
        {
            var post = await _postRepository.GetByIdAsync(postId, cancellationToken);
            if (post is null)
            {
                throw new AppException("Post not found.", 404);
            }

            await EnsureViewerCanAccessPostAsync(currentUserId, post.UserId, post.Privacy, cancellationToken);

            var result = await _postRepository.ToggleLikeAsync(postId, currentUserId, cancellationToken);
            if (result.IsLiked)
            {
                await _notificationService.CreateAndNotifyAsync(
                    post.UserId,
                    currentUserId,
                    NotificationType.Like,
                    post.Id,
                    null,
                    cancellationToken);
            }

            return result;
        }

        internal async Task EnsureViewerCanAccessPostAsync(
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

        private static void ValidatePostPayload(string? content, IReadOnlyCollection<PostMediaItemRequest> mediaItems)
        {
            if (mediaItems.Count > 10)
            {
                throw new AppException("A post can contain at most 10 media items.", 400);
            }

            if (string.IsNullOrWhiteSpace(content) && mediaItems.Count == 0)
            {
                throw new AppException("Post must contain text content or at least one media item.", 400);
            }
        }

        private static int ClampLimit(int limit)
        {
            if (limit <= 0)
            {
                return DefaultPageSize;
            }

            return Math.Min(limit, MaxPageSize);
        }

        private static (DateTime? CreatedAt, Guid? Id) DecodeOptionalCursor(string? cursor)
        {
            if (string.IsNullOrWhiteSpace(cursor))
            {
                return (null, null);
            }

            var decoded = CursorHelper.Decode(cursor);
            return (decoded.CreatedAtUtc, decoded.Id);
        }

        private static string? NormalizeContent(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private async Task TryDeleteAssetsAsync(
            Guid ownerUserId,
            IEnumerable<string> publicIds,
            CancellationToken cancellationToken)
        {
            foreach (var publicId in publicIds)
            {
                if (!MediaOwnershipHelper.IsAssetOwnedByUser(publicId, ownerUserId))
                {
                    continue;
                }

                try
                {
                    await _fileStorageService.DeleteAsync(publicId, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete post media asset with PublicId {PublicId}.", publicId);
                }
            }
        }
    }
}
