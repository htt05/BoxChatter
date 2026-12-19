namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Represents a single interactive action button displayed on a Web Push notification.
    /// </summary>
    /// <param name="Action">The action identifier sent back to the service worker.</param>
    /// <param name="Title">The localized button label.</param>
    public sealed record PushNotificationAction(string Action, string Title);

    /// <summary>
    /// Represents a queued Web Push notification dispatch payload for a chat message or incoming call.
    /// </summary>
    /// <param name="RecipientUserIds">Target user identifiers to receive the push notification.</param>
    /// <param name="ConversationId">The conversation identifier.</param>
    /// <param name="Title">The notification title.</param>
    /// <param name="Body">The truncated notification preview body.</param>
    /// <param name="IconUrl">Optional HTTPS icon URL for the notification.</param>
    /// <param name="PayloadType">The payload category (<c>message</c> or <c>incoming-call</c>).</param>
    /// <param name="TimeToLiveSeconds">Optional push TTL override in seconds.</param>
    /// <param name="Tag">Optional notification tag override.</param>
    /// <param name="RequireInteraction">Whether the OS notification should remain visible until dismissed.</param>
    /// <param name="TargetUrl">Optional target URL opened when the notification is clicked.</param>
    /// <param name="CallId">Optional voice call identifier for incoming-call notifications.</param>
    /// <param name="RejectUrl">Optional absolute URL used by the service worker to reject an incoming call in the background.</param>
    /// <param name="RejectToken">Optional short-lived HMAC token authorizing the background reject request.</param>
    /// <param name="Actions">Optional interactive notification action buttons.</param>
    public sealed record PushDispatchWorkItem(
        IReadOnlyList<Guid> RecipientUserIds,
        Guid ConversationId,
        string Title,
        string Body,
        string? IconUrl = null,
        string PayloadType = "message",
        int? TimeToLiveSeconds = null,
        string? Tag = null,
        bool RequireInteraction = false,
        string? TargetUrl = null,
        Guid? CallId = null,
        string? RejectUrl = null,
        string? RejectToken = null,
        IReadOnlyList<PushNotificationAction>? Actions = null);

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
