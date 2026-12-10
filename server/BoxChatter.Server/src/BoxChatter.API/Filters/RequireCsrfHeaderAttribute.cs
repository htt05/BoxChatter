using System.Diagnostics;
using BoxChatter.Application.Models.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace BoxChatter.API.Filters
{
    /// <summary>
    /// Action filter that mitigates CSRF attacks on cookie-authenticated endpoints
    /// by requiring a non-simple custom header and validating the <c>Origin</c> header when present.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class RequireCsrfHeaderAttribute : Attribute, IAsyncActionFilter
    {
        /// <summary>
        /// The required anti-CSRF header name.
        /// </summary>
        public const string CsrfHeaderName = "X-Requested-With";

        /// <inheritdoc />
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var httpContext = context.HttpContext;
            var headers = httpContext.Request.Headers;

            if (!headers.TryGetValue(CsrfHeaderName, out var headerValue) || string.IsNullOrWhiteSpace(headerValue))
            {
                context.Result = CreateForbiddenResult(
                    httpContext,
                    "Missing required anti-CSRF header.");
                return;
            }

            if (headers.TryGetValue("Origin", out var originValues))
            {
                var origin = originValues.ToString().TrimEnd('/');
                var corsSettings = httpContext.RequestServices
                    .GetService<IOptions<CorsSettings>>()?.Value;

                var allowedOrigins = corsSettings?.AllowedOrigins ?? Array.Empty<string>();
                if (allowedOrigins.Length > 0 &&
                    !allowedOrigins.Any(allowed => string.Equals(
                        allowed.TrimEnd('/'),
                        origin,
                        StringComparison.OrdinalIgnoreCase)))
                {
                    context.Result = CreateForbiddenResult(
                        httpContext,
                        "Request origin is not allowed.");
                    return;
                }
            }

            await next();
        }

        private static ObjectResult CreateForbiddenResult(HttpContext httpContext, string detail)
        {
            var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Forbidden",
                Detail = detail,
                Instance = httpContext.Request.Path
            };

            problemDetails.Extensions["traceId"] = traceId;

            return new ObjectResult(problemDetails)
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
