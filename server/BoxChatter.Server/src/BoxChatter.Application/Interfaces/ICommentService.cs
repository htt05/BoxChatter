using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines business operations for 2-level post comments and replies.
    /// </summary>
    public interface ICommentService
    {
        /// <summary>
        /// Retrieves paginated root comments (or replies when <paramref name="parentId"/> is specified) for a visible post.
        /// </summary>
        Task<CursorPagedResponse<CommentResponse>> GetCommentsAsync(
            Guid currentUserId,
            Guid postId,
            Guid? parentId,
            string? cursor,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a root comment or reply on a visible post, enforcing the 2-level hierarchy limit.
        /// </summary>
        Task<CommentResponse> CreateCommentAsync(
            Guid currentUserId,
            Guid postId,
            CreateCommentRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the content of a comment owned by the current user.
        /// </summary>
        Task<CommentResponse> UpdateCommentAsync(
            Guid currentUserId,
            Guid commentId,
            UpdateCommentRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Soft-deletes a comment when requested by the comment author or the parent post's author.
        /// </summary>
        Task DeleteCommentAsync(
            Guid currentUserId,
            Guid commentId,
            CancellationToken cancellationToken = default);
    }
}
