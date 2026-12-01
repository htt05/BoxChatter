using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines business operations for managing the user friend graph and blocks.
    /// </summary>
    public interface IFriendService
    {
        /// <summary>
        /// Retrieves the authenticated user's accepted friends sorted online-first.
        /// </summary>
        /// <param name="currentUserId">The authenticated user's identifier.</param>
        /// <param name="query">Optional search query to filter friends by name or username.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of friends.</returns>
        Task<IReadOnlyList<FriendItemResponse>> GetFriendsAsync(
            Guid currentUserId,
            string? query = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves suggested friend candidates for the authenticated user.
        /// </summary>
        /// <param name="currentUserId">The authenticated user's identifier.</param>
        /// <param name="limit">The maximum number of suggestions to return.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of suggested users.</returns>
        Task<IReadOnlyList<FriendSuggestionItemResponse>> GetSuggestionsAsync(
            Guid currentUserId,
            int limit = 12,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves incoming or outgoing pending friend requests.
        /// </summary>
        /// <param name="currentUserId">The authenticated user's identifier.</param>
        /// <param name="type">Request direction (<c>received</c> or <c>sent</c>).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of pending friend requests.</returns>
        Task<IReadOnlyList<FriendRequestItemResponse>> GetRequestsAsync(
            Guid currentUserId,
            string type = "received",
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the list of users currently blocked by the authenticated user.
        /// </summary>
        /// <param name="currentUserId">The authenticated user's identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of blocked users.</returns>
        Task<IReadOnlyList<BlockedUserItemResponse>> GetBlockedUsersAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Sends a new friend request from the authenticated user to <paramref name="targetId"/>.
        /// </summary>
        /// <param name="currentUserId">The sender's identifier.</param>
        /// <param name="targetId">The recipient's identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The created pending request summary.</returns>
        Task<FriendRequestItemResponse> SendRequestAsync(
            Guid currentUserId,
            Guid targetId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Cancels a pending outgoing friend request sent to <paramref name="targetId"/>.
        /// </summary>
        /// <param name="currentUserId">The original sender's identifier.</param>
        /// <param name="targetId">The recipient's identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task CancelRequestAsync(
            Guid currentUserId,
            Guid targetId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Accepts a pending incoming friend request.
        /// </summary>
        /// <param name="currentUserId">The recipient's identifier.</param>
        /// <param name="requestId">The friendship request identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task AcceptRequestAsync(
            Guid currentUserId,
            Guid requestId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Declines and removes a pending incoming friend request.
        /// </summary>
        /// <param name="currentUserId">The recipient's identifier.</param>
        /// <param name="requestId">The friendship request identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task DeclineRequestAsync(
            Guid currentUserId,
            Guid requestId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes an existing accepted friendship with <paramref name="friendId"/>.
        /// </summary>
        /// <param name="currentUserId">The authenticated user's identifier.</param>
        /// <param name="friendId">The friend's user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task UnfriendAsync(
            Guid currentUserId,
            Guid friendId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Blocks <paramref name="targetId"/>, overriding any existing pending or accepted relationship.
        /// </summary>
        /// <param name="currentUserId">The blocker's identifier.</param>
        /// <param name="targetId">The target user's identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task BlockUserAsync(
            Guid currentUserId,
            Guid targetId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a block previously initiated by the authenticated user.
        /// </summary>
        /// <param name="currentUserId">The blocker's identifier.</param>
        /// <param name="targetId">The previously blocked user's identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task UnblockUserAsync(
            Guid currentUserId,
            Guid targetId,
            CancellationToken cancellationToken = default);
    }
}
