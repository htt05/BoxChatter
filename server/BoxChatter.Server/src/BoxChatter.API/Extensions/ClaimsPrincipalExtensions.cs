using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BoxChatter.Domain.Exceptions;

namespace BoxChatter.API.Extensions
{
    /// <summary>
    /// Extension methods for extracting authenticated user identity information from <see cref="ClaimsPrincipal"/>.
    /// </summary>
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>
        /// Extracts the authenticated user's <see cref="Guid"/> identifier from JWT claims.
        /// </summary>
        /// <param name="principal">The claims principal associated with the current HTTP request.</param>
        /// <returns>The parsed user identifier.</returns>
        /// <exception cref="AppException">Thrown with HTTP 401 when the user claim is missing or invalid.</exception>
        public static Guid GetCurrentUserId(this ClaimsPrincipal principal)
        {
            var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

            if (!Guid.TryParse(rawUserId, out var userId))
            {
                throw new AppException("Invalid user identity claim.", StatusCodes.Status401Unauthorized);
            }

            return userId;
        }

        /// <summary>
        /// Attempts to extract the authenticated user's <see cref="Guid"/> identifier without throwing.
        /// </summary>
        /// <param name="principal">The claims principal associated with the current HTTP request.</param>
        /// <returns>The parsed user identifier when present and valid; otherwise, <c>null</c>.</returns>
        public static Guid? TryGetCurrentUserId(this ClaimsPrincipal? principal)
        {
            var rawUserId = principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);

            return Guid.TryParse(rawUserId, out var userId) ? userId : null;
        }
    }
}
