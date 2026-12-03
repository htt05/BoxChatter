using BoxChatter.API.Hubs;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using Microsoft.AspNetCore.SignalR;

namespace BoxChatter.API.Services
{
    /// <summary>
    /// SignalR-backed implementation of <see cref="INotificationNotifier"/> targeting <see cref="ChatterHub"/>.
    /// </summary>
    public sealed class SignalRNotificationNotifier : INotificationNotifier
    {
        private readonly IHubContext<ChatterHub> _hubContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="SignalRNotificationNotifier"/> class.
        /// </summary>
        /// <param name="hubContext">The SignalR hub context for <see cref="ChatterHub"/>.</param>
        public SignalRNotificationNotifier(IHubContext<ChatterHub> hubContext)
        {
            _hubContext = hubContext;
        }

        /// <inheritdoc />
        public async Task NotifyNotificationReceivedAsync(
            Guid recipientId,
            NotificationResponse notification,
            CancellationToken cancellationToken = default)
        {
            await _hubContext.Clients.Group(ChatterHub.GetUserGroup(recipientId))
                .SendAsync("ReceiveNotification", notification, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyNotificationsRemovedAsync(
            Guid recipientId,
            IReadOnlyList<Guid> notificationIds,
            int unreadCount,
            CancellationToken cancellationToken = default)
        {
            if (notificationIds.Count == 0)
            {
                return;
            }

            await _hubContext.Clients.Group(ChatterHub.GetUserGroup(recipientId))
                .SendAsync("NotificationsRemoved", notificationIds, unreadCount, cancellationToken);
        }
    }
}
