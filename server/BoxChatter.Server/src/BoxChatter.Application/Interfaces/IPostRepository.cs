using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines data access operations for <see cref="Post"/>, <see cref="PostMedia"/>, and <see cref="PostLike"/>.
    /// </summary>
    public interface IPostRepository : IGenericRepository<Post>
    {
        /// <summary>
        /// Retrieves a paginated News Feed for <paramref name="viewerId"/> using composite cursor pagination.
        /// </summary>
        /// <param name="viewerId">The authenticated viewer's user identifier.</param>
        /// <param name="cursorCreatedAt">Optional cursor UTC timestamp.</param>
        /// <param name="cursorId">Optional cursor post identifier.</param>
        /// <param name="limit">The page size.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paged list of visible posts.</returns>
        Task<CursorPagedResponse<PostResponse>> GetFeedAsync(
            Guid viewerId,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a paginated list of posts on <paramref name="targetUserId"/>'s profile wall
        /// filtered by relationship privacy and block rules.
        /// </summary>
        /// <param name="viewerId">The authenticated viewer's user identifier.</param>
        /// <param name="targetUserId">The profile owner's user identifier.</param>
        /// <param name="isSelf"><c>true</c> if the viewer is the profile owner.</param>
        /// <param name="isFriend"><c>true</c> if the viewer and profile owner are accepted friends.</param>
        /// <param name="cursorCreatedAt">Optional cursor UTC timestamp.</param>
        /// <param name="cursorId">Optional cursor post identifier.</param>
        /// <param name="limit">The page size.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paged list of visible profile posts.</returns>
        Task<CursorPagedResponse<PostResponse>> GetUserPostsAsync(
            Guid viewerId,
            Guid targetUserId,
            bool isSelf,
            bool isFriend,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a single post projection with author, ordered media, engagement counts, and viewer like status.
        /// </summary>
        /// <param name="postId">The post identifier.</param>
        /// <param name="viewerId">The authenticated viewer's user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The projected <see cref="PostResponse"/> if found; otherwise, <c>null</c>.</returns>
        Task<PostResponse?> GetPostResponseByIdAsync(
            Guid postId,
            Guid viewerId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a tracked <see cref="Post"/> entity including its <see cref="Post.MediaItems"/> collection.
        /// </summary>
        /// <param name="postId">The post identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The tracked <see cref="Post"/> if found; otherwise, <c>null</c>.</returns>
        Task<Post?> GetByIdWithMediaAsync(Guid postId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Stages removal of obsolete <see cref="PostMedia"/> entities from the context.
        /// </summary>
        /// <param name="mediaItems">The media entities to remove.</param>
        void RemoveMediaItems(IEnumerable<PostMedia> mediaItems);

        /// <summary>
        /// Toggles the like state for (<paramref name="postId"/>, <paramref name="userId"/>) idempotently.
        /// </summary>
        /// <param name="postId">The post identifier.</param>
        /// <param name="userId">The user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated like state and total likes count.</returns>
        Task<PostLikeResponse> ToggleLikeAsync(
            Guid postId,
            Guid userId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns the subset of <paramref name="externalPostIds"/> that already exist for <paramref name="externalSource"/>,
        /// including soft-deleted posts so deleted imports are not recreated.
        /// </summary>
        /// <param name="externalSource">The external source identifier (e.g., <c>"Rss"</c>).</param>
        /// <param name="externalPostIds">Candidate external post identifiers.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A set of already-persisted external post identifiers.</returns>
        Task<HashSet<string>> GetExistingExternalPostIdsAsync(
            string externalSource,
            IEnumerable<string> externalPostIds,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a batch of expired external posts (including soft-deleted rows and media items) for retention cleanup.
        /// </summary>
        Task<IReadOnlyList<Post>> GetExpiredExternalPostsAsync(
            string externalSource,
            DateTime cutoffUtc,
            int batchSize,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Permanently removes the specified posts along with their dependent media, likes, and comments.
        /// </summary>
        void RemovePostsHard(IEnumerable<Post> posts);
    }
}
