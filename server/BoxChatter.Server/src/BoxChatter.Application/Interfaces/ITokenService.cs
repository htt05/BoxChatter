using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines JWT access token and refresh token generation and hashing operations.
    /// </summary>
    public interface ITokenService
    {
        /// <summary>
        /// Generates a signed JWT access token for the specified user.
        /// </summary>
        /// <param name="user">The authenticated user.</param>
        /// <returns>A tuple containing the serialized JWT token and its UTC expiration timestamp.</returns>
        (string Token, DateTime ExpiresAt) GenerateAccessToken(User user);

        /// <summary>
        /// Generates a cryptographically secure random raw refresh token encoded as Base64Url.
        /// </summary>
        /// <returns>The raw refresh token string.</returns>
        string GenerateRefreshToken();

        /// <summary>
        /// Computes the SHA-256 hex hash of a raw refresh token for database storage.
        /// </summary>
        /// <param name="rawToken">The raw refresh token.</param>
        /// <returns>The lowercase hexadecimal SHA-256 hash string.</returns>
        string HashToken(string rawToken);
    }
}
