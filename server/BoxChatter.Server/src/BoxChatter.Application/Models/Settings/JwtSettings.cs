namespace BoxChatter.Application.Models.Settings
{
    /// <summary>
    /// Configuration settings for JWT generation, validation, and refresh token cookies.
    /// </summary>
    public class JwtSettings
    {
        /// <summary>
        /// The configuration section name in appsettings.
        /// </summary>
        public const string SectionName = "JwtSettings";

        /// <summary>
        /// Gets or sets the symmetric signing secret key (minimum 32 characters).
        /// </summary>
        public string SecretKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the expected JWT issuer.
        /// </summary>
        public string Issuer { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the expected JWT audience.
        /// </summary>
        public string Audience { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the access token lifetime in minutes.
        /// </summary>
        public int AccessTokenExpirationMinutes { get; set; } = 15;

        /// <summary>
        /// Gets or sets the refresh token lifetime in days.
        /// </summary>
        public int RefreshTokenExpirationDays { get; set; } = 7;

        /// <summary>
        /// Gets or sets the HttpOnly cookie name used to store the refresh token.
        /// </summary>
        public string CookieName { get; set; } = "boxchatter_refresh_token";

        /// <summary>
        /// Gets or sets the SameSite mode for the refresh token cookie (<c>Lax</c>, <c>Strict</c>, or <c>None</c>).
        /// </summary>
        public string CookieSameSite { get; set; } = "Lax";

        /// <summary>
        /// Gets or sets a value indicating whether the refresh token cookie always requires HTTPS.
        /// </summary>
        public bool RequireHttpsCookie { get; set; }
    }
}
