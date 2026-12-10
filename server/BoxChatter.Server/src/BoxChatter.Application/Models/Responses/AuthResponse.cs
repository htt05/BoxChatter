namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Response returned after successful authentication or token refresh.
    /// </summary>
    public class AuthResponse
    {
        /// <summary>
        /// Gets or sets the short-lived JWT access token.
        /// </summary>
        public string AccessToken { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the UTC expiration timestamp of the access token.
        /// </summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// Gets or sets the authenticated user's summary information.
        /// </summary>
        public UserSummaryResponse User { get; set; } = null!;
    }
}
