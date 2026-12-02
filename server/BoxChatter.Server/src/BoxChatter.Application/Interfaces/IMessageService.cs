using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Provides business operations for sending, fetching, and recalling chat messages.
    /// </summary>
    public interface IMessageService
    {
        /// <summary>
        /// Retrieves cursor-paginated message history for a conversation.
        /// </summary>
        Task<CursorPagedResponse<MessageResponse>> GetMessagesAsync(
            Guid currentUserId,
            Guid conversationId,
            string? cursor,
            int limit,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Sends a new text, image, or file message in a conversation and broadcasts it in real time.
        /// </summary>
        Task<MessageResponse> SendMessageAsync(
            Guid currentUserId,
            Guid conversationId,
            SendMessageRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Recalls a message sent by the current user, cleans up stored media, and notifies participants.
        /// </summary>
        Task DeleteMessageAsync(
            Guid currentUserId,
            Guid messageId,
            CancellationToken cancellationToken = default);
    }
}
