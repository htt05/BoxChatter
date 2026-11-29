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
    }
}
