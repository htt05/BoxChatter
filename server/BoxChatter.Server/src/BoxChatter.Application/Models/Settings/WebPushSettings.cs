namespace BoxChatter.Application.Models.Settings
{
    /// <summary>
    /// Configuration settings for W3C Web Push (VAPID) notifications.
    /// </summary>
    public class WebPushSettings
    {
        /// <summary>
        /// Configuration section name in appsettings.
        /// </summary>
        public const string SectionName = "WebPushSettings";

        /// <summary>
        /// Gets or sets a value indicating whether server-side Web Push dispatch is enabled.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets the VAPID subject (<c>mailto:...</c> or <c>https://...</c>), required by Apple APNs and FCM.
        /// </summary>
        public string Subject { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Base64Url-encoded VAPID public key shared with browser clients.
        /// </summary>
        public string PublicKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Base64Url-encoded VAPID private key kept secret on the server.
        /// </summary>
        public string PrivateKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether Web Push is enabled and all required VAPID fields are validly configured.
        /// </summary>
        public bool IsConfigured =>
            Enabled
            && IsValidSubject(Subject)
            && !string.IsNullOrWhiteSpace(PublicKey)
            && !string.IsNullOrWhiteSpace(PrivateKey)
            && !PublicKey.StartsWith('<')
            && !PrivateKey.StartsWith('<');

        /// <summary>
        /// Validates that the VAPID subject uses <c>mailto:</c> or <c>https://</c> as required by Web Push gateways.
        /// </summary>
        /// <param name="subject">The configured subject string.</param>
        /// <returns><c>true</c> if valid; otherwise, <c>false</c>.</returns>
        public static bool IsValidSubject(string? subject)
        {
            if (string.IsNullOrWhiteSpace(subject))
            {
                return false;
            }

            var trimmed = subject.Trim();
            if (trimmed.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Length > "mailto:".Length && trimmed.Contains('@');
            }

            return Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
                && uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        }
    }
}
