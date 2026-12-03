using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;

namespace BoxChatter.Application.Services
{
    /// <summary>
    /// Implements notification creation, anti-spam deduplication, real-time SignalR delivery, and read state management.
    /// </summary>
    public class NotificationService : INotificationService
    {
        private const int DefaultPageSize = 20;
        private const int MaxPageSize = 50;
        private static readonly TimeSpan LikeDeduplicationWindow = TimeSpan.FromHours(24);

        private readonly INotificationRepository _notificationRepository;
        private readonly INotificationNotifier _notificationNotifier;
        private readonly IUnitOfWork _unitOfWork;

        /// <summary>
        /// Initializes a new instance of the <see cref="NotificationService"/> class.
        /// </summary>
        /// <param name="notificationRepository">The notification repository.</param>
        /// <param name="notificationNotifier">The real-time notification dispatcher.</param>
        /// <param name="unitOfWork">The unit of work for atomic persistence.</param>
        public NotificationService(
            INotificationRepository notificationRepository,
            INotificationNotifier notificationNotifier,
            IUnitOfWork unitOfWork)
        {
            _notificationRepository = notificationRepository;
            _notificationNotifier = notificationNotifier;
            _unitOfWork = unitOfWork;
        }

        /// <inheritdoc />
        public async Task CreateAndNotifyAsync(
            Guid recipientId,
            Guid actorId,
            NotificationType type,
            Guid referenceId,
            Guid? secondaryReferenceId = null,
            CancellationToken cancellationToken = default)
        {
            if (recipientId == actorId)
            {
                return;
            }

            var now = DateTime.UtcNow;

            if (type == NotificationType.Like)
            {
                var cutoffUtc = now - LikeDeduplicationWindow;
                var existingLike = await _notificationRepository.GetActiveLikeNotificationAsync(
                    recipientId,
                    actorId,
                    referenceId,
                    cutoffUtc,
                    cancellationToken);

                if (existingLike is not null)
                {
                    existingLike.CreatedAt = now;
                    _notificationRepository.Update(existingLike);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    if (!existingLike.IsRead)
                    {
                        var updatedDto = await _notificationRepository.GetNotificationResponseByIdAsync(
                            existingLike.Id,
                            cancellationToken);
                        if (updatedDto is not null)
                        {
                            await _notificationNotifier.NotifyNotificationReceivedAsync(
                                recipientId,
                                updatedDto,
                                cancellationToken);
                        }
                    }

                    return;
                }
            }

            var notification = new Notification
            {
                Id = UuidGenerator.NewUuidV7(),
                RecipientId = recipientId,
                ActorId = actorId,
                Type = type,
                ReferenceId = referenceId,
                SecondaryReferenceId = secondaryReferenceId,
                IsRead = false,
                CreatedAt = now
            };

            await _notificationRepository.AddAsync(notification, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var response = await _notificationRepository.GetNotificationResponseByIdAsync(
                notification.Id,
                cancellationToken);

            if (response is not null)
            {
                await _notificationNotifier.NotifyNotificationReceivedAsync(
                    recipientId,
                    response,
                    cancellationToken);
            }
        }

        /// <inheritdoc />
        public async Task<NotificationPagedResponse> GetNotificationsAsync(
            Guid currentUserId,
            string? cursor,
            int limit,
            bool unreadOnly,
            CancellationToken cancellationToken = default)
        {
            var normalizedLimit = limit <= 0 ? DefaultPageSize : Math.Min(limit, MaxPageSize);

            DateTime? cursorCreatedAt = null;
            Guid? cursorId = null;

            if (!string.IsNullOrWhiteSpace(cursor))
            {
                var decoded = CursorHelper.Decode(cursor);
                cursorCreatedAt = decoded.CreatedAtUtc;
                cursorId = decoded.Id;
            }

            return await _notificationRepository.GetNotificationsAsync(
                currentUserId,
                cursorCreatedAt,
                cursorId,
                normalizedLimit,
                unreadOnly,
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task<NotificationUnreadCountResponse> GetUnreadCountAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            var count = await _notificationRepository.GetUnreadCountAsync(currentUserId, cancellationToken);
            return new NotificationUnreadCountResponse { UnreadCount = count };
        }

        /// <inheritdoc />
        public async Task<NotificationUnreadCountResponse> MarkAsReadAsync(
            Guid currentUserId,
            Guid notificationId,
            CancellationToken cancellationToken = default)
        {
            var notification = await _notificationRepository.GetByIdAsync(notificationId, cancellationToken);
            if (notification is null)
            {
                throw new AppException("Notification not found.", 404);
            }

            if (notification.RecipientId != currentUserId)
            {
                throw new AppException("You do not have permission to access this notification.", 403);
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                _notificationRepository.Update(notification);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            var unreadCount = await _notificationRepository.GetUnreadCountAsync(currentUserId, cancellationToken);
            return new NotificationUnreadCountResponse { UnreadCount = unreadCount };
        }

        /// <inheritdoc />
        public async Task<NotificationUnreadCountResponse> MarkAllAsReadAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            await _notificationRepository.MarkAllAsReadAsync(currentUserId, cancellationToken);
            return new NotificationUnreadCountResponse { UnreadCount = 0 };
        }

        /// <inheritdoc />
        public async Task RemoveFriendRequestNotificationAsync(
            Guid recipientId,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            var removedIds = await _notificationRepository.DeleteFriendRequestNotificationsAsync(
                recipientId,
                actorId,
                cancellationToken);

            if (removedIds.Count == 0)
            {
                return;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            var unreadCount = await _notificationRepository.GetUnreadCountAsync(recipientId, cancellationToken);
            await _notificationNotifier.NotifyNotificationsRemovedAsync(
                recipientId,
                removedIds,
                unreadCount,
                cancellationToken);
        }
    }
}
