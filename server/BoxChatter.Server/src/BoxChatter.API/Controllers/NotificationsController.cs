using BoxChatter.API.Extensions;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BoxChatter.API.Controllers
{
    /// <summary>
    /// Exposes user notification retrieval and read-state management endpoints.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/notifications")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        /// <summary>
        /// Initializes a new instance of the <see cref="NotificationsController"/> class.
        /// </summary>
        /// <param name="notificationService">The notification service.</param>
        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        /// <summary>
        /// Retrieves paginated notifications for the authenticated user using composite cursor pagination.
        /// </summary>
        /// <param name="cursor">Optional Base64Url cursor from the previous page.</param>
        /// <param name="limit">Page size (default 20, max 50).</param>
        /// <param name="unreadOnly">When <c>true</c>, returns only unread notifications.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A paginated notification list including the total unread count.</returns>
        [HttpGet]
        [ProducesResponseType(typeof(NotificationPagedResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<NotificationPagedResponse>> GetNotifications(
            [FromQuery] string? cursor = null,
            [FromQuery] int limit = 20,
            [FromQuery] bool unreadOnly = false,
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _notificationService.GetNotificationsAsync(
                currentUserId,
                cursor,
                limit,
                unreadOnly,
                cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Retrieves the total unread notification count for the authenticated user.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The current unread notification count.</returns>
        [HttpGet("unread-count")]
        [ProducesResponseType(typeof(NotificationUnreadCountResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<NotificationUnreadCountResponse>> GetUnreadCount(
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _notificationService.GetUnreadCountAsync(currentUserId, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Marks a single notification owned by the authenticated user as read.
        /// </summary>
        /// <param name="id">The notification identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated total unread notification count.</returns>
        [HttpPut("{id:guid}/read")]
        [ProducesResponseType(typeof(NotificationUnreadCountResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<NotificationUnreadCountResponse>> MarkAsRead(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _notificationService.MarkAsReadAsync(currentUserId, id, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Marks all unread notifications of the authenticated user as read.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated total unread notification count (zero).</returns>
        [HttpPut("read-all")]
        [ProducesResponseType(typeof(NotificationUnreadCountResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<NotificationUnreadCountResponse>> MarkAllAsRead(
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _notificationService.MarkAllAsReadAsync(currentUserId, cancellationToken);
            return Ok(result);
        }
    }
}
