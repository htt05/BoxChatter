using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines user profile retrieval, editing, search, and friend-list operations.
    /// </summary>
    public interface IUserService
    {
        /// <summary>
        /// Retrieves a user's profile relative to the authenticated viewer's relationship.
        /// </summary>
        /// <param name="currentUserId">The authenticated viewer's identifier.</param>
        /// <param name="targetUserId">The profile owner's identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The resolved <see cref="UserProfileResponse"/>.</returns>
        Task<UserProfileResponse> GetProfileAsync(
            Guid currentUserId,
            Guid targetUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the authenticated user's profile details and cleans up replaced media assets.
        /// </summary>
        /// <param name="currentUserId">The authenticated user's identifier.</param>
        /// <param name="request">The profile update payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated <see cref="UserProfileResponse"/>.</returns>
        Task<UserProfileResponse> UpdateProfileAsync(
            Guid currentUserId,
            UpdateProfileRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Searches active users by username or full name, excluding the viewer and blocked relationships.
        /// </summary>
        /// <param name="currentUserId">The authenticated viewer's identifier.</param>
        /// <param name="query">The search keyword (minimum 2 non-whitespace characters).</param>
        /// <param name="limit">The maximum number of results to return.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of matching user summaries with relationship statuses.</returns>
        Task<IReadOnlyList<UserSearchItemResponse>> SearchUsersAsync(
            Guid currentUserId,
            string? query,
            int limit = 20,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the accepted friends list of a target user for display on their profile.
        /// </summary>
        /// <param name="currentUserId">The authenticated viewer's identifier.</param>
        /// <param name="targetUserId">The profile owner's identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of accepted friends with mutual friend counts.</returns>
        Task<IReadOnlyList<FriendItemResponse>> GetUserFriendsAsync(
            Guid currentUserId,
            Guid targetUserId,
            CancellationToken cancellationToken = default);
    }
}
