using System.Text.Json;
using BoxChatter.API.Middleware;
using BoxChatter.Domain.Exceptions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;

namespace BoxChatter.Tests.Middleware
{
    /// <summary>
    /// Unit tests for <see cref="GlobalExceptionMiddleware"/>.
    /// </summary>
    public class GlobalExceptionMiddlewareTests
    {
        private readonly Mock<ILogger<GlobalExceptionMiddleware>> _loggerMock;
        private readonly Mock<IHostEnvironment> _environmentMock;

        /// <summary>
        /// Initializes test dependencies for <see cref="GlobalExceptionMiddlewareTests"/>.
        /// </summary>
        public GlobalExceptionMiddlewareTests()
        {
            _loggerMock = new Mock<ILogger<GlobalExceptionMiddleware>>();
            _environmentMock = new Mock<IHostEnvironment>();
        }

        /// <summary>
        /// Verifies that unhandled exceptions in Production hide internal details and return RFC 7807 ProblemDetails.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WhenUnhandledExceptionInProduction_HidesSensitiveDetails()
        {
            // Arrange
            _environmentMock.Setup(e => e.EnvironmentName).Returns(Environments.Production);
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Path = "/api/test";
            httpContext.Response.Body = new MemoryStream();

            RequestDelegate next = _ => throw new InvalidOperationException("Sensitive SQL error");
            var middleware = new GlobalExceptionMiddleware(next, _loggerMock.Object, _environmentMock.Object);

            // Act
            await middleware.InvokeAsync(httpContext);

            // Assert
            httpContext.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
            httpContext.Response.ContentType.Should().Be("application/problem+json");

            httpContext.Response.Body.Position = 0;
            var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(httpContext.Response.Body);
            problem.Should().NotBeNull();
            problem!.Status.Should().Be(StatusCodes.Status500InternalServerError);
            problem.Detail.Should().NotContain("Sensitive SQL error");
            problem.Extensions.Should().ContainKey("traceId");
            problem.Extensions.Should().NotContainKey("stackTrace");
        }

        /// <summary>
        /// Verifies that unhandled exceptions in Development expose the exception message and stack trace.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WhenUnhandledExceptionInDevelopment_ExposesExceptionMessage()
        {
            // Arrange
            _environmentMock.Setup(e => e.EnvironmentName).Returns(Environments.Development);
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Path = "/api/test";
            httpContext.Response.Body = new MemoryStream();

            RequestDelegate next = _ => throw new InvalidOperationException("Detailed dev failure");
            var middleware = new GlobalExceptionMiddleware(next, _loggerMock.Object, _environmentMock.Object);

            // Act
            await middleware.InvokeAsync(httpContext);

            // Assert
            httpContext.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
            httpContext.Response.Body.Position = 0;
            var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(httpContext.Response.Body);
            problem.Should().NotBeNull();
            problem!.Detail.Should().Be("Detailed dev failure");
            problem.Extensions.Should().ContainKey("traceId");
        }

        /// <summary>
        /// Verifies that <see cref="AppException"/> maps to its configured HTTP status code.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WhenAppExceptionIsThrown_ReturnsConfiguredStatusCode()
        {
            // Arrange
            _environmentMock.Setup(e => e.EnvironmentName).Returns(Environments.Production);
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Path = "/api/items/1";
            httpContext.Response.Body = new MemoryStream();

            RequestDelegate next = _ => throw new AppException("Item not found", StatusCodes.Status404NotFound);
            var middleware = new GlobalExceptionMiddleware(next, _loggerMock.Object, _environmentMock.Object);

            // Act
            await middleware.InvokeAsync(httpContext);

            // Assert
            httpContext.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
            httpContext.Response.Body.Position = 0;
            var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(httpContext.Response.Body);
            problem.Should().NotBeNull();
            problem!.Title.Should().Be("Not Found");
            problem.Detail.Should().Be("Item not found");
        }
    }
}
