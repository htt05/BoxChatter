using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Exceptions;
using Mapster;
using Microsoft.Extensions.Options;

namespace BoxChatter.Application.Services
{
    /// <summary>
    /// Implements user authentication, refresh token rotation, and password management.
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IFriendshipRepository _friendshipRepository;
        private readonly IPresenceTracker _presenceTracker;
        private readonly IChatNotifier _chatNotifier;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ITokenService _tokenService;
        private readonly JwtSettings _jwtSettings;

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthService"/> class.
        /// </summary>
        /// <param name="userRepository">The user repository.</param>
        /// <param name="refreshTokenRepository">The refresh token repository.</param>
        /// <param name="friendshipRepository">The friendship repository used for offline notifications.</param>
        /// <param name="presenceTracker">The active connection presence tracker.</param>
        /// <param name="chatNotifier">The real-time chat notifier.</param>
        /// <param name="unitOfWork">The unit of work for atomic persistence.</param>
        /// <param name="passwordHasher">The password hashing service.</param>
        /// <param name="tokenService">The JWT and refresh token service.</param>
        /// <param name="jwtSettings">The JWT and cookie configuration settings.</param>
        public AuthService(
            IUserRepository userRepository,
            IRefreshTokenRepository refreshTokenRepository,
            IFriendshipRepository friendshipRepository,
            IPresenceTracker presenceTracker,
            IChatNotifier chatNotifier,
            IUnitOfWork unitOfWork,
            IPasswordHasher passwordHasher,
            ITokenService tokenService,
            IOptions<JwtSettings> jwtSettings)
        {
            _userRepository = userRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _friendshipRepository = friendshipRepository;
            _presenceTracker = presenceTracker;
            _chatNotifier = chatNotifier;
            _unitOfWork = unitOfWork;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
            _jwtSettings = jwtSettings.Value;
        }

        /// <inheritdoc />
        public async Task<(AuthResponse Response, string RawRefreshToken)> RegisterAsync(
            RegisterRequest request,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            var normalizedUsername = request.Username.Trim().ToLowerInvariant();
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var trimmedFullName = request.FullName.Trim();

            var exists = await _userRepository.ExistsByEmailOrUsernameAsync(
                normalizedEmail,
                normalizedUsername,
                cancellationToken);

            if (exists)
            {
                throw new AppException("Email or username is already in use.", 409);
            }

            var user = new User
            {
                Id = UuidGenerator.NewUuidV7(),
                Username = normalizedUsername,
                Email = normalizedEmail,
                PasswordHash = _passwordHasher.Hash(request.Password),
                FullName = trimmedFullName,
                CreatedAt = DateTime.UtcNow
            };

            await _userRepository.AddAsync(user, cancellationToken);

            var result = await IssueSessionTokensAsync(user, ipAddress, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return result;
        }

        /// <inheritdoc />
        public async Task<(AuthResponse Response, string RawRefreshToken)> LoginAsync(
            LoginRequest request,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            var normalizedIdentifier = request.Identifier.Trim().ToLowerInvariant();

            var user = normalizedIdentifier.Contains('@')
                ? await _userRepository.GetByEmailAsync(normalizedIdentifier, cancellationToken)
                : await _userRepository.GetByUsernameAsync(normalizedIdentifier, cancellationToken);

            if (user is null || user.IsBot || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            {
                throw new AppException("Invalid email/username or password.", 401);
            }

            var result = await IssueSessionTokensAsync(user, ipAddress, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return result;
        }

        /// <inheritdoc />
        public async Task<(AuthResponse Response, string? RawRefreshToken)> RefreshTokenAsync(
            string? rawRefreshToken,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(rawRefreshToken))
            {
                throw new AppException("Refresh token is missing.", 401);
            }

            var tokenHash = _tokenService.HashToken(rawRefreshToken);
            var existingToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

            if (existingToken is null)
            {
                throw new AppException("Invalid refresh token.", 401);
            }

            if (existingToken.IsRevoked)
            {
                // Possible token theft: revoke all active sessions for this user.
                await _refreshTokenRepository.RevokeAllUserTokensAsync(existingToken.UserId, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                throw new AppException("Refresh token reuse detected. All sessions have been revoked.", 401);
            }

            if (existingToken.IsExpired)
            {
                throw new AppException("Refresh token has expired.", 401);
            }

            var now = DateTime.UtcNow;
            var totalLifetime = TimeSpan.FromDays(_jwtSettings.RefreshTokenExpirationDays);
            var elapsed = now - existingToken.CreatedAt;

            string? newRawRefreshToken = null;
            if (elapsed >= totalLifetime / 2)
            {
                newRawRefreshToken = _tokenService.GenerateRefreshToken();
                var newTokenHash = _tokenService.HashToken(newRawRefreshToken);

                existingToken.RevokedAt = now;
                existingToken.ReplacedByTokenHash = newTokenHash;
                _refreshTokenRepository.Update(existingToken);

                var replacementToken = new RefreshToken
                {
                    Id = UuidGenerator.NewUuidV7(),
                    UserId = existingToken.UserId,
                    TokenHash = newTokenHash,
                    ExpiresAt = now.AddDays(_jwtSettings.RefreshTokenExpirationDays),
                    CreatedByIp = ipAddress,
                    CreatedAt = now
                };

                await _refreshTokenRepository.AddAsync(replacementToken, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            var (accessToken, expiresAt) = _tokenService.GenerateAccessToken(existingToken.User);
            var response = new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = newRawRefreshToken,
                ExpiresAt = expiresAt,
                User = existingToken.User.Adapt<UserSummaryResponse>()
            };

            return (response, newRawRefreshToken);
        }

        /// <inheritdoc />
        public async Task LogoutAsync(
            string? rawRefreshToken,
            Guid? currentUserId = null,
            CancellationToken cancellationToken = default)
        {
            var targetUserId = currentUserId;
            var needsSave = false;

            if (!string.IsNullOrWhiteSpace(rawRefreshToken))
            {
                var tokenHash = _tokenService.HashToken(rawRefreshToken);
                var existingToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

                if (existingToken is not null)
                {
                    if (existingToken.UserId != Guid.Empty)
                    {
                        targetUserId = existingToken.UserId;
                    }

                    if (!existingToken.IsRevoked)
                    {
                        existingToken.RevokedAt = DateTime.UtcNow;
                        _refreshTokenRepository.Update(existingToken);
                        needsSave = true;
                    }
                }
            }

            Guid? offlineUserId = null;
            var offlineAt = DateTime.UtcNow;

            if (targetUserId.HasValue && targetUserId.Value != Guid.Empty)
            {
                var hadConnections = _presenceTracker.ClearUserConnections(targetUserId.Value);
                var user = await _userRepository.GetByIdAsync(targetUserId.Value, cancellationToken);

                if (user is not null && (user.IsOnline || hadConnections))
                {
                    user.IsOnline = false;
                    user.LastSeen = offlineAt;
                    _userRepository.Update(user);
                    needsSave = true;
                    offlineUserId = targetUserId.Value;
                }
            }

            if (needsSave)
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            if (offlineUserId.HasValue)
            {
                var friendIds = await _friendshipRepository.GetAcceptedFriendIdsAsync(offlineUserId.Value, cancellationToken);
                var onlineFriendIds = _presenceTracker.GetOnlineUsers(friendIds);
                if (onlineFriendIds.Count > 0)
                {
                    await _chatNotifier.NotifyUserOfflineAsync(onlineFriendIds, offlineUserId.Value, offlineAt, cancellationToken);
                }
            }
        }

        /// <inheritdoc />
        public async Task<UserSummaryResponse> GetCurrentUserAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);

            if (user is null)
            {
                throw new AppException("User not found.", 404);
            }

            return user.Adapt<UserSummaryResponse>();
        }

        /// <inheritdoc />
        public async Task ChangePasswordAsync(
            Guid userId,
            ChangePasswordRequest request,
            CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);

            if (user is null)
            {
                throw new AppException("User not found.", 404);
            }

            if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
            {
                throw new AppException("Current password is incorrect.", 400);
            }

            user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
            _userRepository.Update(user);

            await _refreshTokenRepository.RevokeAllUserTokensAsync(user.Id, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        private async Task<(AuthResponse Response, string RawRefreshToken)> IssueSessionTokensAsync(
            User user,
            string? ipAddress,
            CancellationToken cancellationToken)
        {
            var (accessToken, expiresAt) = _tokenService.GenerateAccessToken(user);
            var rawRefreshToken = _tokenService.GenerateRefreshToken();
            var tokenHash = _tokenService.HashToken(rawRefreshToken);
            var now = DateTime.UtcNow;

            var refreshToken = new RefreshToken
            {
                Id = UuidGenerator.NewUuidV7(),
                UserId = user.Id,
                TokenHash = tokenHash,
                ExpiresAt = now.AddDays(_jwtSettings.RefreshTokenExpirationDays),
                CreatedByIp = ipAddress,
                CreatedAt = now
            };

            await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);

            var response = new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = rawRefreshToken,
                ExpiresAt = expiresAt,
                User = user.Adapt<UserSummaryResponse>()
            };

            return (response, rawRefreshToken);
        }
    }
}
