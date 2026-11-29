using BoxChatter.API.Filters;
using BoxChatter.Application.Models.Settings;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BoxChatter.Tests.Filters
{
    /// <summary>
    /// Unit tests for <see cref="RequireCsrfHeaderAttribute"/>.
    /// </summary>
    public class RequireCsrfHeaderAttributeTests
    {
        [Fact]
        public async Task OnActionExecutionAsync_WithoutCsrfHeader_Returns403Forbidden()
        {
            // Arrange
            var filter = new RequireCsrfHeaderAttribute();
            var httpContext = new DefaultHttpContext();
            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            var executingContext = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                new object());

            var nextCalled = false;

            // Act
            await filter.OnActionExecutionAsync(executingContext, () =>
            {
                nextCalled = true;
                return Task.FromResult(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object()));
            });

            // Assert
            nextCalled.Should().BeFalse();
            var result = executingContext.Result.Should().BeOfType<ObjectResult>().Subject;
            result.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task OnActionExecutionAsync_WithDisallowedOrigin_Returns403Forbidden()
        {
            // Arrange
            var filter = new RequireCsrfHeaderAttribute();
            var services = new ServiceCollection();
            services.AddSingleton(Options.Create(new CorsSettings
            {
                AllowedOrigins = ["https://app.boxchatter.com"]
            }));

            var httpContext = new DefaultHttpContext
            {
                RequestServices = services.BuildServiceProvider()
            };
            httpContext.Request.Headers[RequireCsrfHeaderAttribute.CsrfHeaderName] = "XMLHttpRequest";
            httpContext.Request.Headers["Origin"] = "https://evil.com";

            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            var executingContext = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                new object());

            var nextCalled = false;

            // Act
            await filter.OnActionExecutionAsync(executingContext, () =>
            {
                nextCalled = true;
                return Task.FromResult(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object()));
            });

            // Assert
            nextCalled.Should().BeFalse();
            var result = executingContext.Result.Should().BeOfType<ObjectResult>().Subject;
            result.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task OnActionExecutionAsync_WithValidHeaderAndAllowedOrigin_CallsNext()
        {
            // Arrange
            var filter = new RequireCsrfHeaderAttribute();
            var services = new ServiceCollection();
            services.AddSingleton(Options.Create(new CorsSettings
            {
                AllowedOrigins = ["https://app.boxchatter.com"]
            }));

            var httpContext = new DefaultHttpContext
            {
                RequestServices = services.BuildServiceProvider()
            };
            httpContext.Request.Headers[RequireCsrfHeaderAttribute.CsrfHeaderName] = "XMLHttpRequest";
            httpContext.Request.Headers["Origin"] = "https://app.boxchatter.com";

            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            var executingContext = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                new object());

            var nextCalled = false;

            // Act
            await filter.OnActionExecutionAsync(executingContext, () =>
            {
                nextCalled = true;
                return Task.FromResult(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object()));
            });

            // Assert
            nextCalled.Should().BeTrue();
            executingContext.Result.Should().BeNull();
        }
    }
}
