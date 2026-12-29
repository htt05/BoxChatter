using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Repository implementation for <see cref="Notification"/> queries, anti-spam lookups, and read state updates.
    /// </summary>
    public class NotificationRepository : GenericRepository<Notification>, INotificationRepository
    {
        private readonly AppDbContext _dbContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="NotificationRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public NotificationRepository(AppDbContext dbContext)
            : base(dbContext)
        {
            _dbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<NotificationPagedResponse> GetNotificationsAsync(
            Guid recipientId,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            bool unreadOnly,
            CancellationToken cancellationToken = default)
        {
            var query = _dbContext.Notifications
                .AsNoTracking()
                .Where(n => n.RecipientId == recipientId);

            if (unreadOnly)
            {
                query = query.Where(n => !n.IsRead);
            }

            if (cursorCreatedAt.HasValue && cursorId.HasValue)
            {
                var cursorTime = cursorCreatedAt.Value;
                var cursorNotificationId = cursorId.Value;
                query = query.Where(n =>
                    n.CreatedAt < cursorTime ||
                    (n.CreatedAt == cursorTime && n.Id.CompareTo(cursorNotificationId) < 0));
            }

            var rows = await ProjectNotifications(
                    query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id))
                .Take(limit + 1)
                .ToListAsync(cancellationToken);

            var hasMore = rows.Count > limit;
            var items = hasMore ? rows.Take(limit).ToList() : rows;
            var nextCursor = hasMore && items.Count > 0
                ? CursorHelper.Encode(items[^1].CreatedAt, items[^1].Id)
                : null;

            var unreadCount = await GetUnreadCountAsync(recipientId, cancellationToken);

            return new NotificationPagedResponse
            {
                Items = items,
                NextCursor = nextCursor,
                HasMore = hasMore,
                UnreadCount = unreadCount
            };
        }

        /// <inheritdoc />
        public async Task<int> GetUnreadCountAsync(Guid recipientId, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Notifications
                .AsNoTracking()
                .CountAsync(n => n.RecipientId == recipientId && !n.IsRead, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<Notification?> GetActiveLikeNotificationAsync(
            Guid recipientId,
            Guid actorId,
            Guid postId,
            DateTime cutoffUtc,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Notifications
                .Where(n =>
                    n.RecipientId == recipientId &&
                    n.ActorId == actorId &&
                    n.Type == NotificationType.Like &&
                    n.ReferenceId == postId &&
                    (!n.IsRead || n.CreatedAt >= cutoffUtc))
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<NotificationResponse?> GetNotificationResponseByIdAsync(
            Guid notificationId,
            CancellationToken cancellationToken = default)
        {
            return await ProjectNotifications(
                    _dbContext.Notifications.AsNoTracking().Where(n => n.Id == notificationId))
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task MarkAllAsReadAsync(Guid recipientId, CancellationToken cancellationToken = default)
        {
            if (_dbContext.Database.IsRelational())
            {
                await _dbContext.Notifications
                    .Where(n => n.RecipientId == recipientId && !n.IsRead)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(n => n.IsRead, true),
                        cancellationToken);
                return;
            }

            var unreadItems = await _dbContext.Notifications
                .Where(n => n.RecipientId == recipientId && !n.IsRead)
                .ToListAsync(cancellationToken);

            if (unreadItems.Count == 0)
            {
                return;
            }

            foreach (var item in unreadItems)
            {
                item.IsRead = true;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Guid>> DeleteFriendRequestNotificationsAsync(
            Guid recipientId,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            var matches = await _dbContext.Notifications
                .Where(n =>
                    n.RecipientId == recipientId &&
                    n.ActorId == actorId &&
                    n.Type == NotificationType.FriendRequest)
                .ToListAsync(cancellationToken);

            if (matches.Count == 0)
            {
                return Array.Empty<Guid>();
            }

            _dbContext.Notifications.RemoveRange(matches);
            return matches.Select(n => n.Id).ToList();
        }

        /// <inheritdoc />
        public async Task<int> DeleteOldReadNotificationsAsync(
            DateTime cutoffUtc,
            CancellationToken cancellationToken = default)
        {
            if (_dbContext.Database.IsRelational())
            {
                return await _dbContext.Notifications
                    .IgnoreQueryFilters()
                    .Where(n => n.IsRead && n.CreatedAt < cutoffUtc)
                    .ExecuteDeleteAsync(cancellationToken);
            }

            var stale = await _dbContext.Notifications
                .IgnoreQueryFilters()
                .Where(n => n.IsRead && n.CreatedAt < cutoffUtc)
                .ToListAsync(cancellationToken);

            if (stale.Count == 0)
            {
                return 0;
            }

            _dbContext.Notifications.RemoveRange(stale);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return stale.Count;
        }

        private static IQueryable<NotificationResponse> ProjectNotifications(IQueryable<Notification> query)
        {
            return query.Select(n => new NotificationResponse
            {
                Id = n.Id,
                Type = n.Type,
                ReferenceId = n.ReferenceId,
                SecondaryReferenceId = n.SecondaryReferenceId,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt,
                Actor = new NotificationActorResponse
                {
                    Id = n.Actor.Id,
                    Username = n.Actor.Username,
                    FullName = n.Actor.FullName,
                    AvatarUrl = n.Actor.AvatarUrl
                }
            });
        }
    }
}
