namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Represents a queued Web Push notification dispatch payload for a chat message.
    /// </summary>
    /// <param name="RecipientUserIds">Target user identifiers to receive the push notification.</param>
    /// <param name="ConversationId">The conversation identifier.</param>
    /// <param name="Title">The notification title.</param>
    /// <param name="Body">The truncated notification preview body.</param>
    /// <param name="IconUrl">Optional HTTPS icon URL for the notification.</param>
    public sealed record PushDispatchWorkItem(
        IReadOnlyList<Guid> RecipientUserIds,
        Guid ConversationId,
        string Title,
        string Body,
        string? IconUrl = null);

    /// <summary>
    /// Singleton queue abstraction for scheduling non-blocking Web Push notifications.
    /// </summary>
    public interface IWebPushService
    {
        /// <summary>
        /// Enqueues a Web Push notification work item for asynchronous background delivery.
        /// </summary>
        /// <param name="workItem">The push notification payload and recipients.</param>
        void EnqueueMessagePush(PushDispatchWorkItem workItem);
    }

    /// <summary>
    /// Scoped dispatcher responsible for delivering queued Web Push payloads to registered endpoints.
    /// </summary>
    public interface IWebPushDispatcher
    {
        /// <summary>
        /// Dispatches a queued push notification to all active subscriptions of its recipients.
        /// </summary>
        /// <param name="workItem">The push work item to deliver.</param>
        /// <param name="cancellationToken">A token to monitor for shutdown or timeout.</param>
        Task DispatchAsync(PushDispatchWorkItem workItem, CancellationToken cancellationToken = default);
    }
}
