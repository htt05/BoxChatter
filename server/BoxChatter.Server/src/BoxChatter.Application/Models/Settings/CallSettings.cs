namespace BoxChatter.Application.Models.Settings
{
    /// <summary>
    /// Configuration settings for 1-1 WebRTC voice calling, STUN/TURN credentials, timeouts, and rate limits.
    /// </summary>
    public class CallSettings
    {
        /// <summary>
        /// The configuration section name in <c>appsettings.json</c>.
        /// </summary>
        public const string SectionName = "CallSettings";

        /// <summary>
        /// Gets or sets a value indicating whether voice calling is enabled.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Gets or sets the STUN server URLs provided to WebRTC clients.
        /// </summary>
        public string[] StunUrls { get; set; } =
        [
            "stun:stun.l.google.com:19302",
            "stun:stun.cloudflare.com:3478"
        ];

        /// <summary>
        /// Gets or sets the TURN server URLs (UDP/TCP/TLS) provided to WebRTC clients.
        /// </summary>
        public string[] TurnUrls { get; set; } = [];

        /// <summary>
        /// Gets or sets the shared secret used for coturn TURN REST API (HMAC-SHA1) temporary credentials.
        /// </summary>
        public string TurnSharedSecret { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets an optional static TURN username fallback when managed TURN providers are used.
        /// </summary>
        public string TurnStaticUsername { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets an optional static TURN credential fallback when managed TURN providers are used.
        /// </summary>
        public string TurnStaticCredential { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Cloudflare Realtime TURN Key ID for dynamic short-lived ICE server generation.
        /// </summary>
        public string CloudflareTurnKeyId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Cloudflare Realtime TURN API token used to sign credential requests server-side.
        /// </summary>
        public string CloudflareTurnApiToken { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the lifetime in seconds for generated TURN REST API credentials.
        /// </summary>
        public int TurnCredentialTtlSeconds { get; set; } = 3600;

        /// <summary>
        /// Gets or sets the ringing timeout in seconds before a call becomes <c>Missed</c>.
        /// </summary>
        public int RingingTimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Gets or sets the grace window in seconds to allow ICE/SignalR reconnection before ending an active call.
        /// </summary>
        public int ReconnectGraceSeconds { get; set; } = 12;

        /// <summary>
        /// Gets or sets the server safety cap for maximum active call duration in seconds (default 4 hours).
        /// </summary>
        public int MaxCallDurationSeconds { get; set; } = 14400;

        /// <summary>
        /// Gets or sets the maximum number of calls a single user can initiate per minute.
        /// </summary>
        public int MaxCallsPerMinutePerUser { get; set; } = 10;

        /// <summary>
        /// Gets or sets the maximum number of WebRTC signaling packets a user can relay per minute.
        /// </summary>
        public int MaxSignalingPacketsPerMinute { get; set; } = 180;

        /// <summary>
        /// Gets or sets the maximum allowed SDP payload length in characters.
        /// </summary>
        public int MaxSdpLength { get; set; } = 16384;

        /// <summary>
        /// Gets or sets the maximum allowed ICE candidate payload length in characters.
        /// </summary>
        public int MaxIceCandidateLength { get; set; } = 2048;

        /// <summary>
        /// Gets or sets the lifetime in seconds of the HMAC reject token embedded in Web Push payloads.
        /// </summary>
        public int PushRejectTokenTtlSeconds { get; set; } = 45;

        /// <summary>
        /// Gets or sets the optional public API base URL used inside Web Push <c>rejectUrl</c> payloads.
        /// </summary>
        public string PublicApiBaseUrl { get; set; } = string.Empty;
    }
}
