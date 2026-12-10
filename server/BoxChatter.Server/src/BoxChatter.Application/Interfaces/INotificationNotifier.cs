using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Broadcasts real-time notifications to connected user sessions.
    /// </summary>
    public interface INotificationNotifier
    {
        /// <summary>
        /// Pushes a notification payload to the recipient's personal SignalR channel.
        /// </summary>
        /// <param name="recipientId">The recipient user identifier.</param>
        /// <param name="notification">The notification DTO to deliver.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyNotificationReceivedAsync(
            Guid recipientId,
            NotificationResponse notification,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies the recipient's active sessions that previously sent notifications were revoked/removed.
        /// </summary>
        /// <param name="recipientId">The recipient user identifier.</param>
        /// <param name="notificationIds">The removed notification identifiers.</param>
        /// <param name="unreadCount">The recipient's updated unread notification count.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task NotifyNotificationsRemovedAsync(
            Guid recipientId,
            IReadOnlyList<Guid> notificationIds,
            int unreadCount,
            CancellationToken cancellationToken = default);
    }
}
