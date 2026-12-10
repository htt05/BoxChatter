using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines data access operations for <see cref="Comment"/> entities.
    /// </summary>
    public interface ICommentRepository : IGenericRepository<Comment>
    {
        /// <summary>
        /// Retrieves paginated root comments (<c>ParentCommentId == null</c>) for a post in ascending chronological order,
        /// including up to 3 preview replies and total reply count per root comment.
        /// </summary>
        /// <param name="postId">The post identifier.</param>
        /// <param name="cursorCreatedAt">Optional cursor UTC timestamp.</param>
        /// <param name="cursorId">Optional cursor comment identifier.</param>
        /// <param name="limit">The page size.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paged list of root comments.</returns>
        Task<CursorPagedResponse<CommentResponse>> GetRootCommentsAsync(
            Guid postId,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves paginated replies for a specific root comment in ascending chronological order.
        /// </summary>
        /// <param name="postId">The post identifier.</param>
        /// <param name="parentCommentId">The root comment identifier.</param>
        /// <param name="cursorCreatedAt">Optional cursor UTC timestamp.</param>
        /// <param name="cursorId">Optional cursor comment identifier.</param>
        /// <param name="limit">The page size.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paged list of replies.</returns>
        Task<CursorPagedResponse<CommentResponse>> GetRepliesAsync(
            Guid postId,
            Guid parentCommentId,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a projected <see cref="CommentResponse"/> by its identifier.
        /// </summary>
        /// <param name="commentId">The comment identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The projected comment if found; otherwise, <c>null</c>.</returns>
        Task<CommentResponse?> GetCommentResponseByIdAsync(
            Guid commentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a comment with its parent post author identifier for authorization checks.
        /// </summary>
        /// <param name="commentId">The comment identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The tracked <see cref="Comment"/> with <see cref="Comment.Post"/> loaded, or <c>null</c>.</returns>
        Task<Comment?> GetByIdWithPostAsync(
            Guid commentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Soft-deletes all non-deleted replies belonging to a root comment.
        /// </summary>
        /// <param name="parentCommentId">The root comment identifier.</param>
        /// <param name="deletedAtUtc">The UTC deletion timestamp.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task SoftDeleteRepliesAsync(
            Guid parentCommentId,
            DateTime deletedAtUtc,
            CancellationToken cancellationToken = default);
    }
}
