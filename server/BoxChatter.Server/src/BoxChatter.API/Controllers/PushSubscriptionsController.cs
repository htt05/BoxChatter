using BoxChatter.API.Extensions;
using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Models.Settings;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace BoxChatter.API.Controllers
{
    /// <summary>
    /// Exposes Web Push VAPID configuration and per-device subscription management endpoints.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/push-subscriptions")]
    public class PushSubscriptionsController : ControllerBase
    {
        private readonly IUserPushSubscriptionRepository _subscriptionRepository;
        private readonly IOptionsMonitor<WebPushSettings> _webPushSettings;
        private readonly IValidator<UpsertPushSubscriptionRequest> _upsertValidator;
        private readonly IValidator<RemovePushSubscriptionRequest> _removeValidator;

        /// <summary>
        /// Initializes a new instance of the <see cref="PushSubscriptionsController"/> class.
        /// </summary>
        public PushSubscriptionsController(
            IUserPushSubscriptionRepository subscriptionRepository,
            IOptionsMonitor<WebPushSettings> webPushSettings,
            IValidator<UpsertPushSubscriptionRequest> upsertValidator,
            IValidator<RemovePushSubscriptionRequest> removeValidator)
        {
            _subscriptionRepository = subscriptionRepository;
            _webPushSettings = webPushSettings;
            _upsertValidator = upsertValidator;
            _removeValidator = removeValidator;
        }

        /// <summary>
        /// Returns whether Web Push is enabled on the server along with the VAPID public key.
        /// </summary>
        /// <returns>The public Web Push configuration.</returns>
        [HttpGet("config")]
        [ProducesResponseType(typeof(WebPushConfigResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public ActionResult<WebPushConfigResponse> GetConfig()
        {
            var settings = _webPushSettings.CurrentValue;
            if (!settings.IsConfigured)
            {
                return Ok(new WebPushConfigResponse
                {
                    Enabled = false,
                    PublicKey = null
                });
            }

            return Ok(new WebPushConfigResponse
            {
                Enabled = true,
                PublicKey = settings.PublicKey.Trim()
            });
        }

        /// <summary>
        /// Registers or updates the current browser's Web Push subscription for the authenticated user.
        /// </summary>
        /// <param name="request">The browser PushSubscription keys and endpoint.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>204 No Content upon success.</returns>
        [HttpPost]
        [EnableRateLimiting(RateLimitExtensions.PushSubscriptionPolicy)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Subscribe(
            [FromBody] UpsertPushSubscriptionRequest request,
            CancellationToken cancellationToken)
        {
            var validationResult = await _upsertValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var endpointHash = PushPayloadHelper.ComputeEndpointHash(request.Endpoint);
            var userAgent = Request.Headers.UserAgent.ToString();

            await _subscriptionRepository.UpsertAsync(
                currentUserId,
                request.Endpoint,
                endpointHash,
                request.P256dh,
                request.Auth,
                userAgent,
                cancellationToken);

            return NoContent();
        }

        /// <summary>
        /// Unsubscribes the specified push endpoint for the authenticated user via POST (proxy-safe).
        /// </summary>
        /// <param name="request">The endpoint payload to remove.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>204 No Content.</returns>
        [HttpPost("unsubscribe")]
        [EnableRateLimiting(RateLimitExtensions.PushSubscriptionPolicy)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public Task<IActionResult> UnsubscribePost(
            [FromBody] RemovePushSubscriptionRequest request,
            CancellationToken cancellationToken)
        {
            return RemoveSubscriptionCoreAsync(request, cancellationToken);
        }

        /// <summary>
        /// Unsubscribes the specified push endpoint for the authenticated user via DELETE.
        /// </summary>
        /// <param name="endpoint">Optional endpoint passed via query string.</param>
        /// <param name="request">Optional endpoint passed via request body.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>204 No Content.</returns>
        [HttpDelete]
        [EnableRateLimiting(RateLimitExtensions.PushSubscriptionPolicy)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public Task<IActionResult> UnsubscribeDelete(
            [FromQuery] string? endpoint,
            [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] RemovePushSubscriptionRequest? request,
            CancellationToken cancellationToken)
        {
            var payload = new RemovePushSubscriptionRequest
            {
                Endpoint = !string.IsNullOrWhiteSpace(endpoint) ? endpoint : request?.Endpoint ?? string.Empty
            };

            return RemoveSubscriptionCoreAsync(payload, cancellationToken);
        }

        private async Task<IActionResult> RemoveSubscriptionCoreAsync(
            RemovePushSubscriptionRequest request,
            CancellationToken cancellationToken)
        {
            var validationResult = await _removeValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var endpointHash = PushPayloadHelper.ComputeEndpointHash(request.Endpoint);

            await _subscriptionRepository.RemoveByUserAndEndpointHashAsync(
                currentUserId,
                endpointHash,
                cancellationToken);

            return NoContent();
        }
    }
}
