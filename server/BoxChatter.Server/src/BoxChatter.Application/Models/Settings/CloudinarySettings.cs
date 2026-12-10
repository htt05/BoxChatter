namespace BoxChatter.Application.Models.Settings
{
    /// <summary>
    /// Configuration settings for Cloudinary media storage integration.
    /// </summary>
    public class CloudinarySettings
    {
        /// <summary>
        /// Configuration section name in appsettings.
        /// </summary>
        public const string SectionName = "CloudinarySettings";

        /// <summary>
        /// Gets or sets a value indicating whether Cloudinary storage is enabled.
        /// When <c>false</c>, local file storage fallback is used.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets the Cloudinary cloud name.
        /// </summary>
        public string CloudName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Cloudinary API key.
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Cloudinary API secret.
        /// </summary>
        public string ApiSecret { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the root folder prefix in Cloudinary.
        /// </summary>
        public string FolderPrefix { get; set; } = "boxchatter";

        /// <summary>
        /// Gets a value indicating whether valid Cloudinary credentials are configured.
        /// </summary>
        public bool IsConfigured =>
            Enabled
            && !string.IsNullOrWhiteSpace(CloudName)
            && !string.IsNullOrWhiteSpace(ApiKey)
            && !string.IsNullOrWhiteSpace(ApiSecret)
            && !CloudName.StartsWith('<')
            && !ApiKey.StartsWith('<')
            && !ApiSecret.StartsWith('<');
    }
}
