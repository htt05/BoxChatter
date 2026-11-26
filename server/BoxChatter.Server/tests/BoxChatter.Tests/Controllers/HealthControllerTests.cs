using BoxChatter.API.Controllers;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Infrastructure.Data;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;

namespace BoxChatter.Tests.Controllers
{
    /// <summary>
    /// Unit tests for <see cref="HealthController"/>.
    /// </summary>
    public class HealthControllerTests
    {
        private readonly Mock<AppDbContext> _dbContextMock;
        private readonly Mock<DatabaseFacade> _databaseFacadeMock;
        private readonly Mock<IHostEnvironment> _environmentMock;
        private readonly Mock<ILogger<HealthController>> _loggerMock;
        private readonly HealthController _controller;

        /// <summary>
        /// Initializes test dependencies for <see cref="HealthControllerTests"/>.
        /// </summary>
        public HealthControllerTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>().Options;
            _dbContextMock = new Mock<AppDbContext>(options);
            _databaseFacadeMock = new Mock<DatabaseFacade>(_dbContextMock.Object);
            _dbContextMock.Setup(c => c.Database).Returns(_databaseFacadeMock.Object);

            _environmentMock = new Mock<IHostEnvironment>();
            _environmentMock.Setup(e => e.EnvironmentName).Returns("Development");

            _loggerMock = new Mock<ILogger<HealthController>>();
            _controller = new HealthController(_dbContextMock.Object, _environmentMock.Object, _loggerMock.Object);
        }

        /// <summary>
        /// Verifies that <see cref="HealthController.GetHealth"/> returns 200 OK when SQL Server is reachable.
        /// </summary>
        [Fact]
        public async Task GetHealth_WhenDatabaseIsConnected_ReturnsOkWithHealthyResponse()
        {
            // Arrange
            _databaseFacadeMock
                .Setup(d => d.CanConnectAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act
            var result = await _controller.GetHealth(CancellationToken.None);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.StatusCode.Should().Be(StatusCodes.Status200OK);

            var payload = okResult.Value.Should().BeOfType<HealthResponse>().Subject;
            payload.Status.Should().Be("Healthy");
            payload.Database.Should().Be("Connected");
            payload.Environment.Should().Be("Development");
            payload.TimestampUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        }

        /// <summary>
        /// Verifies that <see cref="HealthController.GetHealth"/> returns 503 Service Unavailable when SQL Server is unreachable.
        /// </summary>
        [Fact]
        public async Task GetHealth_WhenDatabaseIsDisconnected_ReturnsServiceUnavailableWithUnhealthyResponse()
        {
            // Arrange
            _databaseFacadeMock
                .Setup(d => d.CanConnectAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            // Act
            var result = await _controller.GetHealth(CancellationToken.None);

            // Assert
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);

            var payload = objectResult.Value.Should().BeOfType<HealthResponse>().Subject;
            payload.Status.Should().Be("Unhealthy");
            payload.Database.Should().Be("Disconnected");
            payload.Environment.Should().Be("Development");
        }

        /// <summary>
        /// Verifies that <see cref="HealthController.GetHealth"/> returns 503 Service Unavailable when probing the database throws an exception.
        /// </summary>
        [Fact]
        public async Task GetHealth_WhenDatabaseCheckThrowsException_ReturnsServiceUnavailable()
        {
            // Arrange
            _databaseFacadeMock
                .Setup(d => d.CanConnectAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Connection failed"));

            // Act
            var result = await _controller.GetHealth(CancellationToken.None);

            // Assert
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);

            var payload = objectResult.Value.Should().BeOfType<HealthResponse>().Subject;
            payload.Status.Should().Be("Unhealthy");
            payload.Database.Should().Be("Disconnected");
        }
    }
}
