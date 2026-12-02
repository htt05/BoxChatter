using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines data access operations for <see cref="Message"/> entities.
    /// </summary>
    public interface IMessageRepository : IGenericRepository<Message>
    {
        /// <summary>
        /// Retrieves cursor-paginated message history for a conversation ordered newest-first.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="cursorCreatedAt">Optional cursor UTC creation timestamp boundary.</param>
        /// <param name="cursorId">Optional cursor message identifier tie-breaker.</param>
        /// <param name="limit">The maximum number of messages to return per page.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paginated response of <see cref="MessageResponse"/>.</returns>
        Task<CursorPagedResponse<MessageResponse>> GetConversationMessagesAsync(
            Guid conversationId,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a single projected message response by identifier.
        /// </summary>
        /// <param name="messageId">The message identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The projected <see cref="MessageResponse"/> if found; otherwise, <c>null</c>.</returns>
        Task<MessageResponse?> GetMessageResponseByIdAsync(
            Guid messageId,
            CancellationToken cancellationToken = default);
    }
}
