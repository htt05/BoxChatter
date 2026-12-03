using System.Net;
using System.Text;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit tests for <see cref="GeminiAiChatService"/> SSE parsing and error handling.
    /// </summary>
    public class GeminiAiChatServiceTests
    {
        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

            public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
            {
                _handler = handler;
            }

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                return Task.FromResult(_handler(request));
            }
        }

        [Fact]
        public async Task StreamReplyAsync_ValidGeminiSseResponse_ShouldYieldParsedChunks()
        {
            // Arrange
            var sseBody = string.Join('\n', new[]
            {
                "data: {\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"Xin \"}]}}]}",
                "",
                "data: {\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"chào!\"}]}}]}",
                ""
            });

            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(sseBody, Encoding.UTF8, "text/event-stream")
            });

            var factoryMock = new Mock<IHttpClientFactory>();
            factoryMock.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(new HttpClient(handler));

            var settings = Options.Create(new AiSettings
            {
                Enabled = true,
                ApiKey = "test-api-key",
                Model = "gemini-3.5-flash-lite"
            });

            var sut = new GeminiAiChatService(
                factoryMock.Object,
                settings,
                NullLogger<GeminiAiChatService>.Instance);

            var chunks = new List<string>();

            // Act
            await foreach (var chunk in sut.StreamReplyAsync("sys", [new AiChatTurn("user", "hi")]))
            {
                chunks.Add(chunk);
            }

            // Assert
            chunks.Should().Equal("Xin ", "chào!");
        }

        [Fact]
        public async Task StreamReplyAsync_WhenGeminiReturns429AndNoFallback_ShouldThrowHttpRequestException()
        {
            // Arrange
            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            var factoryMock = new Mock<IHttpClientFactory>();
            factoryMock.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(new HttpClient(handler));

            var settings = Options.Create(new AiSettings
            {
                Enabled = true,
                ApiKey = "test-api-key"
            });

            var sut = new GeminiAiChatService(
                factoryMock.Object,
                settings,
                NullLogger<GeminiAiChatService>.Instance);

            // Act
            var act = async () =>
            {
                await foreach (var _ in sut.StreamReplyAsync("sys", [new AiChatTurn("user", "hi")]))
                {
                }
            };

            // Assert
            await act.Should().ThrowAsync<HttpRequestException>();
        }
    }
}
