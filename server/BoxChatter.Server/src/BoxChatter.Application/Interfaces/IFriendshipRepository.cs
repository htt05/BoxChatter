using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines data access operations for <see cref="Friendship"/> entities and friend graph queries.
    /// </summary>
    public interface IFriendshipRepository : IGenericRepository<Friendship>
    {
        /// <summary>
        /// Retrieves the friendship record between two users regardless of direction.
        /// </summary>
        /// <param name="userAId">The first user identifier.</param>
        /// <param name="userBId">The second user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The matching <see cref="Friendship"/> record if found; otherwise, <c>null</c>.</returns>
        Task<Friendship?> GetBetweenUsersAsync(
            Guid userAId,
            Guid userBId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves all friendship records connecting <paramref name="currentUserId"/> with any of <paramref name="targetUserIds"/>.
        /// </summary>
        /// <param name="currentUserId">The authenticated user's identifier.</param>
        /// <param name="targetUserIds">The collection of target user identifiers.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of matching friendship records.</returns>
        Task<IReadOnlyList<Friendship>> GetBetweenUserAndTargetsAsync(
            Guid currentUserId,
            IReadOnlyCollection<Guid> targetUserIds,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves accepted friendship records for the specified user with counterpart user details loaded.
        /// </summary>
        /// <param name="userId">The user identifier whose friends are queried.</param>
        /// <param name="searchQuery">Optional search filter applied to friend username or full name.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of accepted friendships.</returns>
        Task<IReadOnlyList<Friendship>> GetAcceptedFriendshipsAsync(
            Guid userId,
            string? searchQuery = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves pending friend requests sent to or sent by the specified user.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="received"><c>true</c> for incoming requests; <c>false</c> for outgoing requests.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of pending friendships ordered newest first.</returns>
        Task<IReadOnlyList<Friendship>> GetPendingRequestsAsync(
            Guid userId,
            bool received,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves all blocked relationships initiated by <paramref name="blockerId"/>.
        /// </summary>
        /// <param name="blockerId">The blocking user's identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of blocked friendship records with addressee user loaded.</returns>
        Task<IReadOnlyList<Friendship>> GetBlockedFriendshipsAsync(
            Guid blockerId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Counts the number of accepted friends for a user.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The total accepted friend count.</returns>
        Task<int> GetFriendsCountAsync(Guid userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Computes mutual friend counts between <paramref name="currentUserId"/> and each user in <paramref name="targetUserIds"/>.
        /// </summary>
        /// <param name="currentUserId">The authenticated user's identifier.</param>
        /// <param name="targetUserIds">The target user identifiers.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A dictionary mapping each target user ID to its mutual friend count.</returns>
        Task<IReadOnlyDictionary<Guid, int>> GetMutualFriendCountsAsync(
            Guid currentUserId,
            IReadOnlyCollection<Guid> targetUserIds,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves suggested friend candidates with no existing friendship record with <paramref name="currentUserId"/>,
        /// ordered by mutual friends count descending.
        /// </summary>
        /// <param name="currentUserId">The authenticated user's identifier.</param>
        /// <param name="limit">The maximum number of suggestions to return.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of friend suggestion items.</returns>
        Task<IReadOnlyList<FriendSuggestionItemResponse>> GetSuggestedUsersAsync(
            Guid currentUserId,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the user identifiers of all accepted friends for <paramref name="userId"/>.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A list of accepted friend user identifiers.</returns>
        Task<List<Guid>> GetAcceptedFriendIdsAsync(
            Guid userId,
            CancellationToken cancellationToken = default);
    }
}
