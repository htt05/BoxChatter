using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BoxChatter.API.Extensions
{
    /// <summary>
    /// Dependency injection extensions for configuring API rate limiting policies.
    /// </summary>
    public static class RateLimitExtensions
    {
        /// <summary>
        /// The strict rate limit policy name applied to login, register, and password change endpoints.
        /// </summary>
        public const string AuthStrictPolicy = "auth-strict";

        /// <summary>
        /// The rate limit policy name applied to refresh token rotation requests.
        /// </summary>
        public const string AuthRefreshPolicy = "auth-refresh";

        /// <summary>
        /// The rate limit policy name applied to creating posts (10 posts per 5 minutes).
        /// </summary>
        public const string CreatePostPolicy = "create-post";

        /// <summary>
        /// The rate limit policy name applied to creating comments (30 comments per 1 minute).
        /// </summary>
        public const string CreateCommentPolicy = "create-comment";

        /// <summary>
        /// The rate limit policy name applied to sending chat messages (60 messages per 1 minute).
        /// </summary>
        public const string SendMessagePolicy = "send-message";

        /// <summary>
        /// The rate limit policy name applied to Web Push subscription updates (30 requests per 1 minute).
        /// </summary>
        public const string PushSubscriptionPolicy = "push-subscription";

        /// <summary>
        /// The rate limit policy name applied to voice call push actions (20 requests per 1 minute).
        /// </summary>
        public const string CallActionPolicy = "call-action";

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// Registers rate limiting policies for authentication endpoints.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        /// <returns>The updated <see cref="IServiceCollection"/> instance.</returns>
        public static IServiceCollection AddRateLimitingPolicies(this IServiceCollection services)
        {
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy(
                    AuthStrictPolicy,
                    context => CreateIpFixedWindowLimiter(context, permitLimit: 5, window: TimeSpan.FromMinutes(1)));

                options.AddPolicy(
                    AuthRefreshPolicy,
                    context => CreateIpFixedWindowLimiter(context, permitLimit: 20, window: TimeSpan.FromMinutes(1)));

                options.AddPolicy(
                    CreatePostPolicy,
                    context => CreateUserOrIpFixedWindowLimiter(context, permitLimit: 10, window: TimeSpan.FromMinutes(5)));

                options.AddPolicy(
                    CreateCommentPolicy,
                    context => CreateUserOrIpFixedWindowLimiter(context, permitLimit: 30, window: TimeSpan.FromMinutes(1)));

                options.AddPolicy(
                    SendMessagePolicy,
                    context => CreateUserOrIpFixedWindowLimiter(context, permitLimit: 60, window: TimeSpan.FromMinutes(1)));

                options.AddPolicy(
                    PushSubscriptionPolicy,
                    context => CreateUserOrIpFixedWindowLimiter(context, permitLimit: 30, window: TimeSpan.FromMinutes(1)));

                options.AddPolicy(
                    CallActionPolicy,
                    context => CreateUserOrIpFixedWindowLimiter(context, permitLimit: 20, window: TimeSpan.FromMinutes(1)));

                options.OnRejected = async (context, cancellationToken) =>
                {
                    var httpContext = context.HttpContext;
                    var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
                    var policyName = httpContext.GetEndpoint()?.Metadata
                        .GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

                    var problemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too Many Requests",
                        Detail = GetRateLimitDetailMessage(policyName),
                        Instance = httpContext.Request.Path
                    };

                    problemDetails.Extensions["traceId"] = traceId;

                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        httpContext.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
                            .ToString(CultureInfo.InvariantCulture);
                    }

                    httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    httpContext.Response.ContentType = "application/problem+json";

                    var payload = JsonSerializer.Serialize(problemDetails, _jsonOptions);
                    await httpContext.Response.WriteAsync(payload, cancellationToken);
                };
            });

            return services;
        }

        /// <summary>
        /// Resolves a context-specific 429 error detail message for the given rate limit policy.
        /// </summary>
        /// <param name="policyName">The matched rate limit policy name, if any.</param>
        /// <returns>A human-readable rate limit error message.</returns>
        public static string GetRateLimitDetailMessage(string? policyName) =>
            policyName switch
            {
                AuthStrictPolicy => "Too many authentication attempts. Please try again in a minute.",
                AuthRefreshPolicy => "Too many token refresh requests. Please try again in a minute.",
                CreatePostPolicy => "You are posting too fast. Please wait a few minutes before creating another post.",
                CreateCommentPolicy => "You are commenting too fast. Please wait a minute and try again.",
                SendMessagePolicy => "You are sending messages too fast. Please wait a moment and try again.",
                PushSubscriptionPolicy => "Too many push subscription updates. Please try again in a minute.",
                _ => "Too many requests. Please try again later."
            };

        private static RateLimitPartition<string> CreateIpFixedWindowLimiter(
            HttpContext context,
            int permitLimit,
            TimeSpan window)
        {
            var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: clientIp,
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = window,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        }

        private static RateLimitPartition<string> CreateUserOrIpFixedWindowLimiter(
            HttpContext context,
            int permitLimit,
            TimeSpan window)
        {
            var userId = context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? context.User?.FindFirst("sub")?.Value;
            var partitionKey = !string.IsNullOrWhiteSpace(userId)
                ? $"user:{userId}"
                : $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

            return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: partitionKey,
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = window,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        }
    }
}
