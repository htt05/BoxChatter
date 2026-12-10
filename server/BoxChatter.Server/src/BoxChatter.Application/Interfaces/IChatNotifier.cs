using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Broadcasts real-time chat events to connected user sessions.
    /// </summary>
    public interface IChatNotifier
    {
        /// <summary>
        /// Notifies target users that a new conversation has been created or they have been added to one.
        /// </summary>
        /// <param name="userIds">The target user identifiers.</param>
        /// <param name="conversation">The conversation snapshot.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyConversationCreatedAsync(
            IEnumerable<Guid> userIds,
            ConversationResponse conversation,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies target users that a conversation's metadata or participants changed.
        /// </summary>
        /// <param name="userIds">The target user identifiers.</param>
        /// <param name="conversation">The updated conversation snapshot.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyConversationUpdatedAsync(
            IEnumerable<Guid> userIds,
            ConversationResponse conversation,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies all participants in a conversation that its shared theme color changed.
        /// </summary>
        /// <param name="participantIds">The participant user identifiers.</param>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="themeColor">The updated hex theme color.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyConversationThemeUpdatedAsync(
            IEnumerable<Guid> participantIds,
            Guid conversationId,
            string themeColor,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies target users that they were removed from or left a conversation.
        /// </summary>
        /// <param name="userIds">The target user identifiers.</param>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyConversationRemovedAsync(
            IEnumerable<Guid> userIds,
            Guid conversationId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies all conversation participants of a newly sent message.
        /// </summary>
        /// <param name="participantIds">The participant user identifiers.</param>
        /// <param name="message">The newly persisted message.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyMessageReceivedAsync(
            IEnumerable<Guid> participantIds,
            MessageResponse message,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies all conversation participants that a message has been recalled.
        /// </summary>
        /// <param name="participantIds">The participant user identifiers.</param>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="messageId">The recalled message identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyMessageDeletedAsync(
            IEnumerable<Guid> participantIds,
            Guid conversationId,
            Guid messageId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies participants in a conversation that a user has read up to a specific message.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="readerId">The user who marked the message as read.</param>
        /// <param name="messageId">The read message identifier.</param>
        /// <param name="readAt">The UTC timestamp when the read event occurred.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyMessageReadAsync(
            Guid conversationId,
            Guid readerId,
            Guid messageId,
            DateTime readAt,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies online friends that a user has transitioned offline.
        /// </summary>
        /// <param name="friendIds">The online friend user identifiers.</param>
        /// <param name="userId">The user identifier who went offline.</param>
        /// <param name="lastSeen">The UTC timestamp when the user went offline.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyUserOfflineAsync(
            IEnumerable<Guid> friendIds,
            Guid userId,
            DateTime lastSeen,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies a user that the AI assistant has started generating a streaming reply.
        /// </summary>
        /// <param name="userId">The target user identifier.</param>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="tempMessageId">A temporary client-side identifier for the streaming message.</param>
        /// <param name="botUserId">The AI bot user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyAiStreamStartAsync(
            Guid userId,
            Guid conversationId,
            Guid tempMessageId,
            Guid botUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Sends a newly generated text chunk from the AI assistant to the user.
        /// </summary>
        /// <param name="userId">The target user identifier.</param>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="tempMessageId">The temporary streaming message identifier.</param>
        /// <param name="chunk">The incremental text chunk.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyAiChunkAsync(
            Guid userId,
            Guid conversationId,
            Guid tempMessageId,
            string chunk,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies the user that the AI response has finished and been persisted to the database.
        /// </summary>
        /// <param name="userId">The target user identifier.</param>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="tempMessageId">The temporary streaming message identifier.</param>
        /// <param name="savedMessage">The persisted message DTO.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyAiStreamEndAsync(
            Guid userId,
            Guid conversationId,
            Guid tempMessageId,
            MessageResponse savedMessage,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies the user that the AI response failed due to rate limits, timeout, or provider errors.
        /// </summary>
        /// <param name="userId">The target user identifier.</param>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="tempMessageId">The temporary streaming message identifier.</param>
        /// <param name="errorMessage">A user-friendly error message.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyAiStreamErrorAsync(
            Guid userId,
            Guid conversationId,
            Guid tempMessageId,
            string errorMessage,
            CancellationToken cancellationToken = default);
    }
}
