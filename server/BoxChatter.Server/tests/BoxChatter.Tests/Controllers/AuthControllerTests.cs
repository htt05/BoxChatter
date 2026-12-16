using System.Text;
using BoxChatter.API.Controllers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Exceptions;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;

namespace BoxChatter.Tests.Controllers
{
    /// <summary>
    /// Unit tests for <see cref="AuthController"/> covering dual-mode refresh token resolution (JSON body and cookie).
    /// </summary>
    public class AuthControllerTests
    {
        private readonly Mock<IAuthService> _authServiceMock;
        private readonly Mock<IValidator<RegisterRequest>> _registerValidatorMock;
        private readonly Mock<IValidator<LoginRequest>> _loginValidatorMock;
        private readonly Mock<IValidator<ChangePasswordRequest>> _changePasswordValidatorMock;
        private readonly JwtSettings _jwtSettings;
        private readonly AuthController _sut;

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthControllerTests"/> class.
        /// </summary>
        public AuthControllerTests()
        {
            _authServiceMock = new Mock<IAuthService>();
            _registerValidatorMock = new Mock<IValidator<RegisterRequest>>();
            _loginValidatorMock = new Mock<IValidator<LoginRequest>>();
            _changePasswordValidatorMock = new Mock<IValidator<ChangePasswordRequest>>();

            _jwtSettings = new JwtSettings
            {
                SecretKey = "Test_SuperSecretKey_AtLeast32Characters!",
                Issuer = "BoxChatter.API",
                Audience = "BoxChatter.Client",
                AccessTokenExpirationMinutes = 15,
                RefreshTokenExpirationDays = 7,
                CookieName = "boxchatter_refresh_token",
                CookieSameSite = "Lax",
                RequireHttpsCookie = false
            };

            _sut = new AuthController(
                _authServiceMock.Object,
                Options.Create(_jwtSettings),
                _registerValidatorMock.Object,
                _loginValidatorMock.Object,
                _changePasswordValidatorMock.Object);
        }

        [Fact]
        public async Task RefreshToken_WithJsonBodyTokenAndNoCookie_UsesBodyToken()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Request.ContentType = "application/json";
            var jsonBytes = Encoding.UTF8.GetBytes("{\"refreshToken\":\"body-refresh-token\"}");
            httpContext.Request.Body = new MemoryStream(jsonBytes);
            httpContext.Request.ContentLength = jsonBytes.Length;

            _sut.ControllerContext = new ControllerContext { HttpContext = httpContext };

            var expectedResponse = new AuthResponse
            {
                AccessToken = "new-access-token",
                RefreshToken = "rotated-refresh-token",
                ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                User = new UserSummaryResponse { Id = Guid.NewGuid(), Username = "alice" }
            };

            _authServiceMock
                .Setup(s => s.RefreshTokenAsync("body-refresh-token", It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((expectedResponse, "rotated-refresh-token"));

            // Act
            var result = await _sut.RefreshToken(CancellationToken.None);

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            var payload = okResult.Value.Should().BeOfType<AuthResponse>().Subject;
            payload.AccessToken.Should().Be("new-access-token");
            payload.RefreshToken.Should().Be("rotated-refresh-token");

            _authServiceMock.Verify(
                s => s.RefreshTokenAsync("body-refresh-token", It.IsAny<string?>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task RefreshToken_WithEmptyBodyAndCookie_FallsBackToCookie()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers.Cookie = $"{_jwtSettings.CookieName}=cookie-refresh-token";

            _sut.ControllerContext = new ControllerContext { HttpContext = httpContext };

            var expectedResponse = new AuthResponse
            {
                AccessToken = "new-access-token",
                RefreshToken = null,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                User = new UserSummaryResponse { Id = Guid.NewGuid(), Username = "alice" }
            };

            _authServiceMock
                .Setup(s => s.RefreshTokenAsync("cookie-refresh-token", It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((expectedResponse, (string?)null));

            // Act
            var result = await _sut.RefreshToken(CancellationToken.None);

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            var payload = okResult.Value.Should().BeOfType<AuthResponse>().Subject;
            payload.RefreshToken.Should().BeNull();

            _authServiceMock.Verify(
                s => s.RefreshTokenAsync("cookie-refresh-token", It.IsAny<string?>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task RefreshToken_WithInvalidJsonBody_ThrowsBadRequestAppException()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Request.ContentType = "application/json";
            var invalidBytes = Encoding.UTF8.GetBytes("{invalid-json");
            httpContext.Request.Body = new MemoryStream(invalidBytes);
            httpContext.Request.ContentLength = invalidBytes.Length;

            _sut.ControllerContext = new ControllerContext { HttpContext = httpContext };

            // Act
            var act = () => _sut.RefreshToken(CancellationToken.None);

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(400);
        }

        [Fact]
        public async Task Logout_WithJsonBodyToken_RevokesProvidedToken()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Request.ContentType = "application/json";
            var jsonBytes = Encoding.UTF8.GetBytes("{\"refreshToken\":\"body-logout-token\"}");
            httpContext.Request.Body = new MemoryStream(jsonBytes);
            httpContext.Request.ContentLength = jsonBytes.Length;

            _sut.ControllerContext = new ControllerContext { HttpContext = httpContext };

            // Act
            var result = await _sut.Logout(CancellationToken.None);

            // Assert
            result.Should().BeOfType<OkResult>();
            _authServiceMock.Verify(
                s => s.LogoutAsync("body-logout-token", null, It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}
