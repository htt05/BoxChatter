using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines data access operations for <see cref="Notification"/> persistence and cursor queries.
    /// </summary>
    public interface INotificationRepository : IGenericRepository<Notification>
    {
        /// <summary>
        /// Retrieves a cursor-paginated list of notifications for a recipient.
        /// </summary>
        /// <param name="recipientId">The recipient user identifier.</param>
        /// <param name="cursorCreatedAt">Optional cursor UTC timestamp.</param>
        /// <param name="cursorId">Optional cursor notification identifier.</param>
        /// <param name="limit">The page size.</param>
        /// <param name="unreadOnly">When <c>true</c>, returns only unread notifications.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paginated response including the total unread count.</returns>
        Task<NotificationPagedResponse> GetNotificationsAsync(
            Guid recipientId,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            bool unreadOnly,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Counts unread notifications for a recipient.
        /// </summary>
        /// <param name="recipientId">The recipient user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The total unread count.</returns>
        Task<int> GetUnreadCountAsync(Guid recipientId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Finds an existing unread or recent (within cutoff window) Like notification for anti-spam upsert.
        /// </summary>
        /// <param name="recipientId">The post owner's user identifier.</param>
        /// <param name="actorId">The user who liked the post.</param>
        /// <param name="postId">The liked post identifier.</param>
        /// <param name="cutoffUtc">The earliest UTC timestamp considered recent for deduplication.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The matching tracked <see cref="Notification"/> if found; otherwise, <c>null</c>.</returns>
        Task<Notification?> GetActiveLikeNotificationAsync(
            Guid recipientId,
            Guid actorId,
            Guid postId,
            DateTime cutoffUtc,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Projects a single notification with actor details for API or SignalR dispatch.
        /// </summary>
        /// <param name="notificationId">The notification identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The projected <see cref="NotificationResponse"/> if found; otherwise, <c>null</c>.</returns>
        Task<NotificationResponse?> GetNotificationResponseByIdAsync(
            Guid notificationId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Marks all unread notifications belonging to <paramref name="recipientId"/> as read.
        /// </summary>
        /// <param name="recipientId">The recipient user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task MarkAllAsReadAsync(Guid recipientId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Stages removal of friend request notifications sent by <paramref name="actorId"/> to <paramref name="recipientId"/>.
        /// </summary>
        /// <param name="recipientId">The recipient user identifier.</param>
        /// <param name="actorId">The requester user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The list of removed notification identifiers.</returns>
        Task<IReadOnlyList<Guid>> DeleteFriendRequestNotificationsAsync(
            Guid recipientId,
            Guid actorId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Permanently deletes read notifications created before <paramref name="cutoffUtc"/>.
        /// </summary>
        Task<int> DeleteOldReadNotificationsAsync(
            DateTime cutoffUtc,
            CancellationToken cancellationToken = default);
    }
}
