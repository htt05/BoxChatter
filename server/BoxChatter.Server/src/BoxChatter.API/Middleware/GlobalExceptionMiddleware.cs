using System.Diagnostics;
using System.Text.Json;
using BoxChatter.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace BoxChatter.API.Middleware
{
    /// <summary>
    /// Middleware that catches unhandled exceptions, logs them, and returns RFC 7807 ProblemDetails JSON responses.
    /// </summary>
    public class GlobalExceptionMiddleware
    {
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;
        private readonly IHostEnvironment _environment;

        /// <summary>
        /// Initializes a new instance of the <see cref="GlobalExceptionMiddleware"/> class.
        /// </summary>
        /// <param name="next">The next middleware delegate in the request pipeline.</param>
        /// <param name="logger">The logger used to record unhandled exceptions.</param>
        /// <param name="environment">The hosting environment used to control error detail exposure.</param>
        public GlobalExceptionMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionMiddleware> logger,
            IHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
        }

        /// <summary>
        /// Executes the middleware for the current HTTP request.
        /// </summary>
        /// <param name="context">The HTTP context for the current request.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                _logger.LogDebug(
                    "Request was aborted by the client on {Method} {Path}.",
                    context.Request.Method,
                    context.Request.Path);

                if (!context.Response.HasStarted)
                {
                    context.Response.StatusCode = 499;
                }
            }
            catch (Exception exception)
            {
                var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

                _logger.LogError(
                    exception,
                    "Unhandled exception on {Method} {Path}. TraceId: {TraceId}",
                    context.Request.Method,
                    context.Request.Path,
                    traceId);

                await WriteProblemDetailsAsync(context, exception, traceId);
            }
        }

        private async Task WriteProblemDetailsAsync(HttpContext context, Exception exception, string traceId)
        {
            var statusCode = exception is AppException appException
                ? appException.StatusCode
                : StatusCodes.Status500InternalServerError;

            var title = statusCode switch
            {
                StatusCodes.Status400BadRequest => "Bad Request",
                StatusCodes.Status401Unauthorized => "Unauthorized",
                StatusCodes.Status403Forbidden => "Forbidden",
                StatusCodes.Status404NotFound => "Not Found",
                StatusCodes.Status409Conflict => "Conflict",
                _ => "Internal Server Error"
            };

            var detail = _environment.IsDevelopment() || exception is AppException
                ? exception.Message
                : "An unexpected error occurred. Please contact support if the problem persists.";

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            };

            problemDetails.Extensions["traceId"] = traceId;

            if (_environment.IsDevelopment() && exception is not AppException)
            {
                problemDetails.Extensions["stackTrace"] = exception.StackTrace;
            }

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";

            var payload = JsonSerializer.Serialize(problemDetails, _jsonOptions);
            await context.Response.WriteAsync(payload);
        }
    }
}
