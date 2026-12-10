using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines data access operations specific to <see cref="User"/> entities.
    /// </summary>
    public interface IUserRepository : IGenericRepository<User>
    {
        /// <summary>
        /// Retrieves a user by normalized lowercase email address.
        /// </summary>
        /// <param name="email">The normalized email address.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The matching user if found; otherwise, <c>null</c>.</returns>
        Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a user by normalized lowercase username.
        /// </summary>
        /// <param name="username">The normalized username.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The matching user if found; otherwise, <c>null</c>.</returns>
        Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);

        /// <summary>
        /// Checks whether any active user already uses the specified email or username.
        /// </summary>
        /// <param name="email">The normalized email address.</param>
        /// <param name="username">The normalized username.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns><c>true</c> if either email or username exists; otherwise, <c>false</c>.</returns>
        Task<bool> ExistsByEmailOrUsernameAsync(string email, string username, CancellationToken cancellationToken = default);

        /// <summary>
        /// Searches active users by username or full name, excluding the viewer and any bidirectionally blocked users.
        /// </summary>
        /// <param name="currentUserId">The authenticated viewer's identifier.</param>
        /// <param name="query">The trimmed search keyword.</param>
        /// <param name="limit">The maximum number of matching users to return.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of matching users.</returns>
        Task<IReadOnlyList<User>> SearchUsersAsync(
            Guid currentUserId,
            string query,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves active users matching any identifier in <paramref name="userIds"/>.
        /// </summary>
        /// <param name="userIds">The collection of user identifiers.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of matching users.</returns>
        Task<IReadOnlyList<User>> GetByIdsAsync(
            IReadOnlyCollection<Guid> userIds,
            CancellationToken cancellationToken = default);
    }
}
