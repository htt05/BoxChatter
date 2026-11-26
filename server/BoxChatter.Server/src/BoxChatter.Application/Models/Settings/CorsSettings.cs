namespace BoxChatter.Application.Models.Settings
{
    /// <summary>
    /// Configuration settings for Cross-Origin Resource Sharing (CORS).
    /// </summary>
    public class CorsSettings
    {
        /// <summary>
        /// Configuration section key used to bind CORS settings.
        /// </summary>
        public const string SectionName = "CorsSettings";

        /// <summary>
        /// Gets or sets the list of allowed origin URLs.
        /// </summary>
        public string[] AllowedOrigins { get; set; } = [];
    }
}
