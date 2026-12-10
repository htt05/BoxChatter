using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines business operations for News Feed, user posts, and post likes.
    /// </summary>
    public interface IPostService
    {
        /// <summary>
        /// Retrieves the authenticated user's News Feed using composite cursor pagination.
        /// </summary>
        Task<CursorPagedResponse<PostResponse>> GetFeedAsync(
            Guid currentUserId,
            string? cursor,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves visible posts on a target user's profile wall.
        /// </summary>
        Task<CursorPagedResponse<PostResponse>> GetUserPostsAsync(
            Guid currentUserId,
            Guid targetUserId,
            string? cursor,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a single post by identifier after enforcing block and privacy rules.
        /// </summary>
        Task<PostResponse> GetPostByIdAsync(
            Guid currentUserId,
            Guid postId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a new post with optional text content and up to 10 media attachments.
        /// </summary>
        Task<PostResponse> CreatePostAsync(
            Guid currentUserId,
            CreatePostRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates an existing post's content, privacy, and media attachments, deleting removed assets from storage.
        /// </summary>
        Task<PostResponse> UpdatePostAsync(
            Guid currentUserId,
            Guid postId,
            UpdatePostRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Soft-deletes a post owned by the current user and cleans up its media assets.
        /// </summary>
        Task DeletePostAsync(
            Guid currentUserId,
            Guid postId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Toggles a like on a visible post idempotently.
        /// </summary>
        Task<PostLikeResponse> ToggleLikeAsync(
            Guid currentUserId,
            Guid postId,
            CancellationToken cancellationToken = default);
    }
}
