using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines business operations for creating, dispatching, querying, and marking notifications as read.
    /// </summary>
    public interface INotificationService
    {
        /// <summary>
        /// Creates (or deduplicates) a notification and pushes it in real time via SignalR,
        /// skipping self-notifications when <paramref name="actorId"/> equals <paramref name="recipientId"/>.
        /// </summary>
        /// <param name="recipientId">The recipient user identifier.</param>
        /// <param name="actorId">The actor user identifier.</param>
        /// <param name="type">The notification category.</param>
        /// <param name="referenceId">The primary navigation reference identifier.</param>
        /// <param name="secondaryReferenceId">Optional secondary navigation reference identifier (e.g., CommentId).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task CreateAndNotifyAsync(
            Guid recipientId,
            Guid actorId,
            NotificationType type,
            Guid referenceId,
            Guid? secondaryReferenceId = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves paginated notifications for the authenticated user.
        /// </summary>
        /// <param name="currentUserId">The authenticated user identifier.</param>
        /// <param name="cursor">Optional Base64Url composite cursor.</param>
        /// <param name="limit">The page size (default 20, max 50).</param>
        /// <param name="unreadOnly">Whether to filter only unread notifications.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paginated list of notifications and total unread count.</returns>
        Task<NotificationPagedResponse> GetNotificationsAsync(
            Guid currentUserId,
            string? cursor,
            int limit,
            bool unreadOnly,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the total unread notification count for the authenticated user.
        /// </summary>
        /// <param name="currentUserId">The authenticated user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The unread notification count response.</returns>
        Task<NotificationUnreadCountResponse> GetUnreadCountAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Marks a single notification as read after verifying ownership.
        /// </summary>
        /// <param name="currentUserId">The authenticated user identifier.</param>
        /// <param name="notificationId">The notification identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated unread count response.</returns>
        Task<NotificationUnreadCountResponse> MarkAsReadAsync(
            Guid currentUserId,
            Guid notificationId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Marks all unread notifications of the authenticated user as read.
        /// </summary>
        /// <param name="currentUserId">The authenticated user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated unread count response (zero).</returns>
        Task<NotificationUnreadCountResponse> MarkAllAsReadAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes pending friend request notifications when the sender cancels a friend request
        /// and syncs the recipient's active sessions via SignalR.
        /// </summary>
        /// <param name="recipientId">The target user identifier who received the request.</param>
        /// <param name="actorId">The user identifier who canceled the request.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task RemoveFriendRequestNotificationAsync(
            Guid recipientId,
            Guid actorId,
            CancellationToken cancellationToken = default);
    }
}
