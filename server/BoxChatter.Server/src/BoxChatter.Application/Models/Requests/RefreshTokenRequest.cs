namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Optional request payload supplying a refresh token when HttpOnly cookies are unavailable.
    /// </summary>
    public class RefreshTokenRequest
    {
        /// <summary>
        /// Gets or sets the raw refresh token.
        /// </summary>
        public string? RefreshToken { get; set; }
    }
}
