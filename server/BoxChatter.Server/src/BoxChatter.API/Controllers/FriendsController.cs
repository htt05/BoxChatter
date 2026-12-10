using BoxChatter.API.Extensions;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BoxChatter.API.Controllers
{
    /// <summary>
    /// Exposes friend list, suggestions, friend request lifecycle, and block management endpoints.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/friends")]
    public class FriendsController : ControllerBase
    {
        private readonly IFriendService _friendService;

        /// <summary>
        /// Initializes a new instance of the <see cref="FriendsController"/> class.
        /// </summary>
        /// <param name="friendService">The friend graph service.</param>
        public FriendsController(IFriendService friendService)
        {
            _friendService = friendService;
        }

        /// <summary>
        /// Retrieves the authenticated user's confirmed friends sorted online-first.
        /// </summary>
        /// <param name="q">Optional filter keyword matching friend full name or username.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The list of accepted friends.</returns>
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<FriendItemResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<FriendItemResponse>>> GetFriends(
            [FromQuery] string? q,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var friends = await _friendService.GetFriendsAsync(currentUserId, q, cancellationToken);
            return Ok(friends);
        }

        /// <summary>
        /// Retrieves suggested friends for the authenticated user ordered by mutual friends count.
        /// </summary>
        /// <param name="limit">The maximum number of suggestions to return (default 12).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The list of suggested users.</returns>
        [HttpGet("suggestions")]
        [ProducesResponseType(typeof(IReadOnlyList<FriendSuggestionItemResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<FriendSuggestionItemResponse>>> GetSuggestions(
            [FromQuery] int limit = 12,
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var suggestions = await _friendService.GetSuggestionsAsync(currentUserId, limit, cancellationToken);
            return Ok(suggestions);
        }

        /// <summary>
        /// Retrieves pending friend requests received by or sent by the authenticated user.
        /// </summary>
        /// <param name="type">The request direction (<c>received</c> or <c>sent</c>).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The list of pending requests.</returns>
        [HttpGet("requests")]
        [ProducesResponseType(typeof(IReadOnlyList<FriendRequestItemResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<FriendRequestItemResponse>>> GetRequests(
            [FromQuery] string type = "received",
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var requests = await _friendService.GetRequestsAsync(currentUserId, type, cancellationToken);
            return Ok(requests);
        }

        /// <summary>
        /// Retrieves users currently blocked by the authenticated user.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The list of blocked users.</returns>
        [HttpGet("blocked")]
        [ProducesResponseType(typeof(IReadOnlyList<BlockedUserItemResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<BlockedUserItemResponse>>> GetBlockedUsers(
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var blockedUsers = await _friendService.GetBlockedUsersAsync(currentUserId, cancellationToken);
            return Ok(blockedUsers);
        }

        /// <summary>
        /// Sends a friend request to the specified target user.
        /// </summary>
        /// <param name="targetId">The recipient user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The created friend request item.</returns>
        [HttpPost("request/{targetId:guid}")]
        [ProducesResponseType(typeof(FriendRequestItemResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<FriendRequestItemResponse>> SendRequest(
            Guid targetId,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var created = await _friendService.SendRequestAsync(currentUserId, targetId, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, created);
        }

        /// <summary>
        /// Cancels a pending outgoing friend request sent to the specified user.
        /// </summary>
        /// <param name="targetId">The recipient user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpDelete("request/{targetId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CancelRequest(
            Guid targetId,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            await _friendService.CancelRequestAsync(currentUserId, targetId, cancellationToken);
            return NoContent();
        }

        /// <summary>
        /// Accepts a pending incoming friend request.
        /// </summary>
        /// <param name="requestId">The friendship request identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpPut("accept/{requestId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> AcceptRequest(
            Guid requestId,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            await _friendService.AcceptRequestAsync(currentUserId, requestId, cancellationToken);
            return NoContent();
        }

        /// <summary>
        /// Declines and deletes a pending incoming friend request.
        /// </summary>
        /// <param name="requestId">The friendship request identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpPut("decline/{requestId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DeclineRequest(
            Guid requestId,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            await _friendService.DeclineRequestAsync(currentUserId, requestId, cancellationToken);
            return NoContent();
        }

        /// <summary>
        /// Removes an existing accepted friendship.
        /// </summary>
        /// <param name="friendId">The friend user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpDelete("{friendId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Unfriend(
            Guid friendId,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            await _friendService.UnfriendAsync(currentUserId, friendId, cancellationToken);
            return NoContent();
        }

        /// <summary>
        /// Blocks the specified user, replacing any existing pending or accepted relationship.
        /// </summary>
        /// <param name="targetId">The target user identifier to block.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpPost("block/{targetId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> BlockUser(
            Guid targetId,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            await _friendService.BlockUserAsync(currentUserId, targetId, cancellationToken);
            return NoContent();
        }

        /// <summary>
        /// Unblocks a user previously blocked by the authenticated user.
        /// </summary>
        /// <param name="targetId">The blocked user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpDelete("block/{targetId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UnblockUser(
            Guid targetId,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            await _friendService.UnblockUserAsync(currentUserId, targetId, cancellationToken);
            return NoContent();
        }
    }
}
