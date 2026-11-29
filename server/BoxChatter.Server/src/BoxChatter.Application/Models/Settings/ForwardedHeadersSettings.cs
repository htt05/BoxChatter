namespace BoxChatter.Application.Models.Settings
{
    /// <summary>
    /// Configuration settings for processing reverse proxy <c>X-Forwarded-*</c> headers.
    /// </summary>
    public class ForwardedHeadersSettings
    {
        /// <summary>
        /// The configuration section name in appsettings.
        /// </summary>
        public const string SectionName = "ForwardedHeadersSettings";

        /// <summary>
        /// Gets or sets a value indicating whether forwarded headers middleware should be enabled.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets the maximum number of proxy hops to process from <c>X-Forwarded-For</c>.
        /// </summary>
        public int ForwardLimit { get; set; } = 1;

        /// <summary>
        /// Gets or sets a value indicating whether to trust any proxy IP (use only on isolated PaaS networks).
        /// </summary>
        public bool TrustAllProxies { get; set; }

        /// <summary>
        /// Gets or sets explicit trusted proxy IP addresses.
        /// </summary>
        public string[] KnownProxies { get; set; } = [];

        /// <summary>
        /// Gets or sets explicit trusted proxy CIDR networks (for example <c>10.0.0.0/8</c>).
        /// </summary>
        public string[] KnownNetworks { get; set; } = [];
    }
}
