using BoxChatter.API.Extensions;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BoxChatter.API.Controllers
{
    /// <summary>
    /// Exposes REST endpoints for WebRTC ICE server credentials, call state lookup, and Web Push call rejection.
    /// </summary>
    [ApiController]
    [Route("api/calls")]
    public class CallsController : ControllerBase
    {
        private readonly ICallService _callService;

        /// <summary>
        /// Initializes a new instance of the <see cref="CallsController"/> class.
        /// </summary>
        public CallsController(ICallService callService)
        {
            _callService = callService;
        }

        /// <summary>
        /// Returns STUN/TURN ICE server configuration with short-lived credentials for the current user.
        /// </summary>
        [HttpGet("ice-servers")]
        [Authorize]
        [ProducesResponseType(typeof(IceServersResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<IceServersResponse>> GetIceServers(CancellationToken cancellationToken)
        {
            var userId = User.GetCurrentUserId();
            var response = await _callService.GetIceServersAsync(userId, cancellationToken);
            return Ok(response);
        }

        /// <summary>
        /// Returns the currently ringing incoming call for the authenticated user, if any.
        /// Used when cold-starting or resuming a PWA from a push notification.
        /// </summary>
        [HttpGet("incoming")]
        [Authorize]
        [ProducesResponseType(typeof(CallSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<ActionResult<CallSessionResponse>> GetPendingIncomingCall(
            CancellationToken cancellationToken)
        {
            var userId = User.GetCurrentUserId();
            var response = await _callService.GetPendingIncomingCallAsync(userId, cancellationToken);
            if (response is null)
            {
                return NoContent();
            }

            return Ok(response);
        }

        /// <summary>
        /// Retrieves the current state of a call session for an authorized caller or callee.
        /// </summary>
        [HttpGet("{id:guid}")]
        [Authorize]
        [ProducesResponseType(typeof(CallSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CallSessionResponse>> GetCallById(
            Guid id,
            CancellationToken cancellationToken)
        {
            var userId = User.GetCurrentUserId();
            var response = await _callService.GetCallByIdAsync(userId, id, cancellationToken);
            return Ok(response);
        }

        /// <summary>
        /// Rejects a ringing incoming call for the authenticated callee.
        /// Used as a reliable fallback when SignalR is still connecting on mobile PWA resume.
        /// </summary>
        [HttpPost("{id:guid}/reject")]
        [Authorize]
        [EnableRateLimiting(RateLimitExtensions.CallActionPolicy)]
        [ProducesResponseType(typeof(CallSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CallSessionResponse>> RejectCall(
            Guid id,
            CancellationToken cancellationToken)
        {
            var userId = User.GetCurrentUserId();
            var response = await _callService.RejectCallAsync(userId, id, cancellationToken);
            return Ok(response);
        }

        /// <summary>
        /// Ends or cancels a call for an authorized participant when SignalR is unavailable.
        /// </summary>
        [HttpPost("{id:guid}/end")]
        [Authorize]
        [EnableRateLimiting(RateLimitExtensions.CallActionPolicy)]
        [ProducesResponseType(typeof(CallSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CallSessionResponse>> EndCall(
            Guid id,
            CancellationToken cancellationToken)
        {
            var userId = User.GetCurrentUserId();
            var response = await _callService.EndCallAsync(userId, id, cancellationToken: cancellationToken);
            return Ok(response);
        }

        /// <summary>
        /// Rejects a ringing incoming call in the background using a short-lived HMAC token from a Web Push notification.
        /// </summary>
        [HttpPost("{id:guid}/reject-push")]
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitExtensions.CallActionPolicy)]
        [ProducesResponseType(typeof(CallSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CallSessionResponse>> RejectFromPush(
            Guid id,
            [FromBody] RejectCallPushRequest request,
            CancellationToken cancellationToken)
        {
            var response = await _callService.RejectCallByPushTokenAsync(
                id,
                request?.Token ?? string.Empty,
                cancellationToken);
            return Ok(response);
        }
    }
}
