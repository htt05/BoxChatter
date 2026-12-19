using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines data access operations for <see cref="Call"/> entities.
    /// </summary>
    public interface ICallRepository : IGenericRepository<Call>
    {
        /// <summary>
        /// Retrieves a call record including caller and callee user details.
        /// </summary>
        /// <param name="callId">The call identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The <see cref="Call"/> entity if found; otherwise, <c>null</c>.</returns>
        Task<Call?> GetByIdWithUsersAsync(Guid callId, CancellationToken cancellationToken = default);
    }
}
