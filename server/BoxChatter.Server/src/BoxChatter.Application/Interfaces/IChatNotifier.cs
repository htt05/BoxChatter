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
    }
}
