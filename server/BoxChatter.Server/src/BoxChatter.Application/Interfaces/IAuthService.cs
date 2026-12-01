using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines authentication, session rotation, and account security operations.
    /// </summary>
    public interface IAuthService
    {
        /// <summary>
        /// Registers a new user account and issues initial access and refresh tokens.
        /// </summary>
        /// <param name="request">The registration details.</param>
        /// <param name="ipAddress">The client IP address.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The authentication response and raw refresh token for cookie storage.</returns>
        Task<(AuthResponse Response, string RawRefreshToken)> RegisterAsync(
            RegisterRequest request,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Authenticates a user by email or username and issues access and refresh tokens.
        /// </summary>
        /// <param name="request">The login credentials.</param>
        /// <param name="ipAddress">The client IP address.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The authentication response and raw refresh token for cookie storage.</returns>
        Task<(AuthResponse Response, string RawRefreshToken)> LoginAsync(
            LoginRequest request,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Validates an active refresh token, rotates it when past half of its lifetime, and issues a new access token.
        /// </summary>
        /// <param name="rawRefreshToken">The raw refresh token from the HttpOnly cookie.</param>
        /// <param name="ipAddress">The client IP address.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The new authentication response and optional replacement raw refresh token (<c>null</c> when not rotated).</returns>
        Task<(AuthResponse Response, string? RawRefreshToken)> RefreshTokenAsync(
            string? rawRefreshToken,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Revokes the provided refresh token if active and marks the associated user offline immediately.
        /// </summary>
        /// <param name="rawRefreshToken">The raw refresh token from the HttpOnly cookie.</param>
        /// <param name="currentUserId">Optional authenticated user identifier fallback when the cookie is absent.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task LogoutAsync(
            string? rawRefreshToken,
            Guid? currentUserId = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the summary profile of the currently authenticated user.
        /// </summary>
        /// <param name="userId">The authenticated user's identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The user's summary profile.</returns>
        Task<UserSummaryResponse> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Changes the authenticated user's password and revokes existing refresh tokens.
        /// </summary>
        /// <param name="userId">The authenticated user's identifier.</param>
        /// <param name="request">The current and new password payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task ChangePasswordAsync(
            Guid userId,
            ChangePasswordRequest request,
            CancellationToken cancellationToken = default);
    }
}
