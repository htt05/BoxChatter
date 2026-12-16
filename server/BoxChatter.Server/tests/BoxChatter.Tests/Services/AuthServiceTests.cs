using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Application.Services;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit tests for <see cref="AuthService"/> covering registration, login, token rotation, reuse detection, and password changes.
    /// </summary>
    public class AuthServiceTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IRefreshTokenRepository> _refreshTokenRepositoryMock;
        private readonly Mock<IFriendshipRepository> _friendshipRepositoryMock;
        private readonly Mock<IPresenceTracker> _presenceTrackerMock;
        private readonly Mock<IChatNotifier> _chatNotifierMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IPasswordHasher> _passwordHasherMock;
        private readonly Mock<ITokenService> _tokenServiceMock;
        private readonly AuthService _sut;

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthServiceTests"/> class.
        /// </summary>
        public AuthServiceTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _refreshTokenRepositoryMock = new Mock<IRefreshTokenRepository>();
            _friendshipRepositoryMock = new Mock<IFriendshipRepository>();
            _presenceTrackerMock = new Mock<IPresenceTracker>();
            _chatNotifierMock = new Mock<IChatNotifier>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _passwordHasherMock = new Mock<IPasswordHasher>();
            _tokenServiceMock = new Mock<ITokenService>();

            _friendshipRepositoryMock
                .Setup(f => f.GetAcceptedFriendIdsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Guid>());
            _presenceTrackerMock
                .Setup(p => p.GetOnlineUsers(It.IsAny<IEnumerable<Guid>>()))
                .Returns(Array.Empty<Guid>());

            var jwtSettings = Options.Create(new JwtSettings
            {
                SecretKey = "Test_SuperSecretKey_AtLeast32Characters!",
                Issuer = "BoxChatter.API",
                Audience = "BoxChatter.Client",
                AccessTokenExpirationMinutes = 15,
                RefreshTokenExpirationDays = 7
            });

            _sut = new AuthService(
                _userRepositoryMock.Object,
                _refreshTokenRepositoryMock.Object,
                _friendshipRepositoryMock.Object,
                _presenceTrackerMock.Object,
                _chatNotifierMock.Object,
                _unitOfWorkMock.Object,
                _passwordHasherMock.Object,
                _tokenServiceMock.Object,
                jwtSettings);
        }

        [Fact]
        public async Task RegisterAsync_WithValidRequest_ReturnsAuthResponseAndHashesPassword()
        {
            // Arrange
            var request = new RegisterRequest
            {
                Username = "Test_User",
                Email = "TestUser@Example.COM",
                Password = "Password123",
                FullName = "  Test User  "
            };

            _userRepositoryMock
                .Setup(r => r.ExistsByEmailOrUsernameAsync("testuser@example.com", "test_user", It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _passwordHasherMock
                .Setup(h => h.Hash("Password123"))
                .Returns("$2a$11$hashedpassword");

            var expiresAt = DateTime.UtcNow.AddMinutes(15);
            _tokenServiceMock
                .Setup(t => t.GenerateAccessToken(It.IsAny<User>()))
                .Returns(("access-jwt-token", expiresAt));
            _tokenServiceMock
                .Setup(t => t.GenerateRefreshToken())
                .Returns("raw-refresh-token");
            _tokenServiceMock
                .Setup(t => t.HashToken("raw-refresh-token"))
                .Returns("hashed-refresh-token");

            // Act
            var (response, rawRefreshToken) = await _sut.RegisterAsync(request, "127.0.0.1");

            // Assert
            response.AccessToken.Should().Be("access-jwt-token");
            response.RefreshToken.Should().Be("raw-refresh-token");
            response.ExpiresAt.Should().Be(expiresAt);
            response.User.Username.Should().Be("test_user");
            response.User.Email.Should().Be("testuser@example.com");
            response.User.FullName.Should().Be("Test User");
            rawRefreshToken.Should().Be("raw-refresh-token");

            _userRepositoryMock.Verify(
                r => r.AddAsync(
                    It.Is<User>(u =>
                        u.Username == "test_user" &&
                        u.Email == "testuser@example.com" &&
                        u.PasswordHash == "$2a$11$hashedpassword" &&
                        u.FullName == "Test User"),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            _refreshTokenRepositoryMock.Verify(
                r => r.AddAsync(
                    It.Is<RefreshToken>(rt => rt.TokenHash == "hashed-refresh-token" && rt.CreatedByIp == "127.0.0.1"),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task RegisterAsync_WhenEmailOrUsernameExists_ThrowsConflictAppException()
        {
            // Arrange
            var request = new RegisterRequest
            {
                Username = "ExistingUser",
                Email = "EXISTING@example.com",
                Password = "Password123",
                FullName = "Existing User"
            };

            _userRepositoryMock
                .Setup(r => r.ExistsByEmailOrUsernameAsync("existing@example.com", "existinguser", It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act
            var act = () => _sut.RegisterAsync(request, "127.0.0.1");

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(409);
            _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task LoginAsync_WithValidEmail_ReturnsAuthResponse()
        {
            // Arrange
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = "alice",
                Email = "alice@example.com",
                PasswordHash = "$2a$11$hash",
                FullName = "Alice"
            };

            var request = new LoginRequest
            {
                Identifier = "  ALICE@example.com ",
                Password = "Password123"
            };

            _userRepositoryMock
                .Setup(r => r.GetByEmailAsync("alice@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _passwordHasherMock
                .Setup(h => h.Verify("Password123", user.PasswordHash))
                .Returns(true);
            _tokenServiceMock
                .Setup(t => t.GenerateAccessToken(user))
                .Returns(("access-token", DateTime.UtcNow.AddMinutes(15)));
            _tokenServiceMock
                .Setup(t => t.GenerateRefreshToken())
                .Returns("raw-refresh");
            _tokenServiceMock
                .Setup(t => t.HashToken("raw-refresh"))
                .Returns("hashed-refresh");

            // Act
            var (response, rawRefreshToken) = await _sut.LoginAsync(request, "127.0.0.1");

            // Assert
            response.AccessToken.Should().Be("access-token");
            response.User.Id.Should().Be(user.Id);
            rawRefreshToken.Should().Be("raw-refresh");
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task LoginAsync_WithValidUsername_ReturnsAuthResponse()
        {
            // Arrange
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = "bob_dev",
                Email = "bob@example.com",
                PasswordHash = "$2a$11$hash",
                FullName = "Bob"
            };

            var request = new LoginRequest
            {
                Identifier = "Bob_Dev",
                Password = "Password123"
            };

            _userRepositoryMock
                .Setup(r => r.GetByUsernameAsync("bob_dev", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _passwordHasherMock
                .Setup(h => h.Verify("Password123", user.PasswordHash))
                .Returns(true);
            _tokenServiceMock
                .Setup(t => t.GenerateAccessToken(user))
                .Returns(("access-token", DateTime.UtcNow.AddMinutes(15)));
            _tokenServiceMock
                .Setup(t => t.GenerateRefreshToken())
                .Returns("raw-refresh");
            _tokenServiceMock
                .Setup(t => t.HashToken("raw-refresh"))
                .Returns("hashed-refresh");

            // Act
            var (response, rawRefreshToken) = await _sut.LoginAsync(request, "127.0.0.1");

            // Assert
            response.AccessToken.Should().Be("access-token");
            response.User.Username.Should().Be("bob_dev");
            rawRefreshToken.Should().Be("raw-refresh");
        }

        [Fact]
        public async Task LoginAsync_WithWrongPassword_ThrowsUnauthorizedAppException()
        {
            // Arrange
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = "alice",
                Email = "alice@example.com",
                PasswordHash = "$2a$11$hash"
            };

            _userRepositoryMock
                .Setup(r => r.GetByUsernameAsync("alice", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _passwordHasherMock
                .Setup(h => h.Verify("WrongPass", user.PasswordHash))
                .Returns(false);

            var request = new LoginRequest { Identifier = "alice", Password = "WrongPass" };

            // Act
            var act = () => _sut.LoginAsync(request, "127.0.0.1");

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(401);
        }

        [Fact]
        public async Task LoginAsync_WhenUserDoesNotExist_ThrowsUnauthorizedAppException()
        {
            // Arrange
            _userRepositoryMock
                .Setup(r => r.GetByUsernameAsync("nobody", It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            var request = new LoginRequest { Identifier = "nobody", Password = "Password123" };

            // Act
            var act = () => _sut.LoginAsync(request, "127.0.0.1");

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(401);
        }

        [Fact]
        public async Task RefreshTokenAsync_WithValidToken_RotatesTokenAndIssuesNewPair()
        {
            // Arrange
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = "alice",
                Email = "alice@example.com",
                FullName = "Alice"
            };

            var existingToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                User = user,
                TokenHash = "old-hash",
                CreatedAt = DateTime.UtcNow.AddDays(-4),
                ExpiresAt = DateTime.UtcNow.AddDays(3),
                RevokedAt = null
            };

            _tokenServiceMock.Setup(t => t.HashToken("old-raw")).Returns("old-hash");
            _refreshTokenRepositoryMock
                .Setup(r => r.GetByTokenHashAsync("old-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingToken);

            _tokenServiceMock.Setup(t => t.GenerateRefreshToken()).Returns("new-raw");
            _tokenServiceMock.Setup(t => t.HashToken("new-raw")).Returns("new-hash");
            _tokenServiceMock
                .Setup(t => t.GenerateAccessToken(user))
                .Returns(("new-access-token", DateTime.UtcNow.AddMinutes(15)));

            // Act
            var (response, newRawRefreshToken) = await _sut.RefreshTokenAsync("old-raw", "127.0.0.1");

            // Assert
            response.AccessToken.Should().Be("new-access-token");
            response.RefreshToken.Should().Be("new-raw");
            newRawRefreshToken.Should().Be("new-raw");
            existingToken.RevokedAt.Should().NotBeNull();
            existingToken.ReplacedByTokenHash.Should().Be("new-hash");

            _refreshTokenRepositoryMock.Verify(r => r.Update(existingToken), Times.Once);
            _refreshTokenRepositoryMock.Verify(
                r => r.AddAsync(
                    It.Is<RefreshToken>(rt => rt.TokenHash == "new-hash" && rt.UserId == user.Id),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task RefreshTokenAsync_WhenWithinHalfLifetime_DoesNotRotateRefreshToken()
        {
            // Arrange
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = "alice",
                Email = "alice@example.com",
                FullName = "Alice"
            };

            var existingToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                User = user,
                TokenHash = "active-hash",
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                ExpiresAt = DateTime.UtcNow.AddDays(6),
                RevokedAt = null
            };

            _tokenServiceMock.Setup(t => t.HashToken("active-raw")).Returns("active-hash");
            _refreshTokenRepositoryMock
                .Setup(r => r.GetByTokenHashAsync("active-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingToken);
            _tokenServiceMock
                .Setup(t => t.GenerateAccessToken(user))
                .Returns(("new-access-token", DateTime.UtcNow.AddMinutes(15)));

            // Act
            var (response, newRawRefreshToken) = await _sut.RefreshTokenAsync("active-raw", "127.0.0.1");

            // Assert
            response.AccessToken.Should().Be("new-access-token");
            response.RefreshToken.Should().BeNull();
            newRawRefreshToken.Should().BeNull();
            existingToken.RevokedAt.Should().BeNull();
            _refreshTokenRepositoryMock.Verify(r => r.Update(It.IsAny<RefreshToken>()), Times.Never);
            _refreshTokenRepositoryMock.Verify(
                r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task RefreshTokenAsync_WithRevokedToken_RevokesAllUserTokensAndThrowsUnauthorized()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var revokedToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TokenHash = "revoked-hash",
                ExpiresAt = DateTime.UtcNow.AddDays(5),
                RevokedAt = DateTime.UtcNow.AddMinutes(-10)
            };

            _tokenServiceMock.Setup(t => t.HashToken("revoked-raw")).Returns("revoked-hash");
            _refreshTokenRepositoryMock
                .Setup(r => r.GetByTokenHashAsync("revoked-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(revokedToken);

            // Act
            var act = () => _sut.RefreshTokenAsync("revoked-raw", "127.0.0.1");

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(401);

            _refreshTokenRepositoryMock.Verify(
                r => r.RevokeAllUserTokensAsync(userId, It.IsAny<CancellationToken>()),
                Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task RefreshTokenAsync_WithExpiredToken_ThrowsUnauthorizedAppException()
        {
            // Arrange
            var expiredToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                TokenHash = "expired-hash",
                ExpiresAt = DateTime.UtcNow.AddMinutes(-1),
                RevokedAt = null
            };

            _tokenServiceMock.Setup(t => t.HashToken("expired-raw")).Returns("expired-hash");
            _refreshTokenRepositoryMock
                .Setup(r => r.GetByTokenHashAsync("expired-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(expiredToken);

            // Act
            var act = () => _sut.RefreshTokenAsync("expired-raw", "127.0.0.1");

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(401);
        }

        [Fact]
        public async Task ChangePasswordAsync_WithIncorrectCurrentPassword_ThrowsBadRequestAppException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var user = new User
            {
                Id = userId,
                PasswordHash = "$2a$11$current"
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _passwordHasherMock
                .Setup(h => h.Verify("WrongCurrent", user.PasswordHash))
                .Returns(false);

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "WrongCurrent",
                NewPassword = "NewPassword123",
                ConfirmNewPassword = "NewPassword123"
            };

            // Act
            var act = () => _sut.ChangePasswordAsync(userId, request);

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(400);
            _refreshTokenRepositoryMock.Verify(
                r => r.RevokeAllUserTokensAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task ChangePasswordAsync_WithValidCurrentPassword_UpdatesHashAndRevokesAllTokens()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var user = new User
            {
                Id = userId,
                PasswordHash = "$2a$11$oldhash"
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _passwordHasherMock
                .Setup(h => h.Verify("OldPass123", "$2a$11$oldhash"))
                .Returns(true);
            _passwordHasherMock
                .Setup(h => h.Hash("NewPass123"))
                .Returns("$2a$11$newhash");

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "OldPass123",
                NewPassword = "NewPass123",
                ConfirmNewPassword = "NewPass123"
            };

            // Act
            await _sut.ChangePasswordAsync(userId, request);

            // Assert
            user.PasswordHash.Should().Be("$2a$11$newhash");
            _userRepositoryMock.Verify(r => r.Update(user), Times.Once);
            _refreshTokenRepositoryMock.Verify(
                r => r.RevokeAllUserTokensAsync(userId, It.IsAny<CancellationToken>()),
                Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task LogoutAsync_WithActiveToken_RevokesToken()
        {
            // Arrange
            var token = new RefreshToken
            {
                Id = Guid.NewGuid(),
                TokenHash = "active-hash",
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                RevokedAt = null
            };

            _tokenServiceMock.Setup(t => t.HashToken("active-raw")).Returns("active-hash");
            _refreshTokenRepositoryMock
                .Setup(r => r.GetByTokenHashAsync("active-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(token);

            // Act
            await _sut.LogoutAsync("active-raw");

            // Assert
            token.RevokedAt.Should().NotBeNull();
            _refreshTokenRepositoryMock.Verify(r => r.Update(token), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task LogoutAsync_WithMissingToken_CompletesWithoutSaving()
        {
            // Arrange
            string? missingToken = null;

            // Act
            await _sut.LogoutAsync(missingToken);

            // Assert
            _refreshTokenRepositoryMock.Verify(
                r => r.GetByTokenHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetCurrentUserAsync_WhenUserExists_ReturnsUserSummary()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var user = new User
            {
                Id = userId,
                Username = "alice",
                Email = "alice@example.com",
                FullName = "Alice Wonderland"
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _sut.GetCurrentUserAsync(userId);

            // Assert
            result.Id.Should().Be(userId);
            result.Username.Should().Be("alice");
            result.Email.Should().Be("alice@example.com");
            result.FullName.Should().Be("Alice Wonderland");
        }

        [Fact]
        public async Task RefreshTokenAsync_WithMissingToken_ThrowsUnauthorizedAppException()
        {
            // Arrange
            string? rawToken = "   ";

            // Act
            var act = () => _sut.RefreshTokenAsync(rawToken, "127.0.0.1");

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(401);
            _refreshTokenRepositoryMock.Verify(
                r => r.GetByTokenHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task RefreshTokenAsync_WithUnknownToken_ThrowsUnauthorizedAppException()
        {
            // Arrange
            _tokenServiceMock.Setup(t => t.HashToken("unknown-raw")).Returns("unknown-hash");
            _refreshTokenRepositoryMock
                .Setup(r => r.GetByTokenHashAsync("unknown-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync((RefreshToken?)null);

            // Act
            var act = () => _sut.RefreshTokenAsync("unknown-raw", "127.0.0.1");

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(401);
        }

        [Fact]
        public async Task LogoutAsync_WithUnknownToken_CompletesWithoutSaving()
        {
            // Arrange
            _tokenServiceMock.Setup(t => t.HashToken("unknown-raw")).Returns("unknown-hash");
            _refreshTokenRepositoryMock
                .Setup(r => r.GetByTokenHashAsync("unknown-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync((RefreshToken?)null);

            // Act
            await _sut.LogoutAsync("unknown-raw");

            // Assert
            _refreshTokenRepositoryMock.Verify(r => r.Update(It.IsAny<RefreshToken>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task LogoutAsync_WithActiveUserSession_MarksUserOfflineClearsPresenceAndNotifiesOnlineFriends()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var onlineFriendId = Guid.NewGuid();
            var offlineFriendId = Guid.NewGuid();
            var user = new User
            {
                Id = userId,
                Username = "johndoe",
                Email = "john@example.com",
                FullName = "John Doe",
                PasswordHash = "hash",
                IsOnline = true
            };
            var activeToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TokenHash = "active-hash",
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            };

            _tokenServiceMock.Setup(t => t.HashToken("active-raw")).Returns("active-hash");
            _refreshTokenRepositoryMock
                .Setup(r => r.GetByTokenHashAsync("active-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(activeToken);
            _userRepositoryMock
                .Setup(u => u.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _presenceTrackerMock.Setup(p => p.ClearUserConnections(userId)).Returns(true);
            _friendshipRepositoryMock
                .Setup(f => f.GetAcceptedFriendIdsAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Guid> { onlineFriendId, offlineFriendId });
            _presenceTrackerMock
                .Setup(p => p.GetOnlineUsers(It.Is<IEnumerable<Guid>>(ids => ids.Contains(onlineFriendId))))
                .Returns(new[] { onlineFriendId });

            // Act
            await _sut.LogoutAsync("active-raw");

            // Assert
            activeToken.IsRevoked.Should().BeTrue();
            user.IsOnline.Should().BeFalse();
            user.LastSeen.Should().NotBeNull();
            _presenceTrackerMock.Verify(p => p.ClearUserConnections(userId), Times.Once);
            _userRepositoryMock.Verify(u => u.Update(user), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _chatNotifierMock.Verify(
                n => n.NotifyUserOfflineAsync(
                    It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { onlineFriendId })),
                    userId,
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task LogoutAsync_WithAlreadyRevokedToken_CompletesWithoutSaving()
        {
            // Arrange
            var revokedToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                TokenHash = "revoked-hash",
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                RevokedAt = DateTime.UtcNow.AddMinutes(-5)
            };

            _tokenServiceMock.Setup(t => t.HashToken("revoked-raw")).Returns("revoked-hash");
            _refreshTokenRepositoryMock
                .Setup(r => r.GetByTokenHashAsync("revoked-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(revokedToken);

            // Act
            await _sut.LogoutAsync("revoked-raw");

            // Assert
            _refreshTokenRepositoryMock.Verify(r => r.Update(It.IsAny<RefreshToken>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetCurrentUserAsync_WhenUserDoesNotExist_ThrowsNotFoundAppException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var act = () => _sut.GetCurrentUserAsync(userId);

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(404);
        }

        [Fact]
        public async Task ChangePasswordAsync_WhenUserDoesNotExist_ThrowsNotFoundAppException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "OldPass123",
                NewPassword = "NewPass123",
                ConfirmNewPassword = "NewPass123"
            };

            // Act
            var act = () => _sut.ChangePasswordAsync(userId, request);

            // Assert
            var exception = await act.Should().ThrowAsync<AppException>();
            exception.Which.StatusCode.Should().Be(404);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
