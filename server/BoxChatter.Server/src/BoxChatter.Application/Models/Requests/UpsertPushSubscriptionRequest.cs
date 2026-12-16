namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for registering or updating a browser Web Push subscription.
    /// </summary>
    public class UpsertPushSubscriptionRequest
    {
        /// <summary>
        /// Gets or sets the push service endpoint URL.
        /// </summary>
        public string Endpoint { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the client P-256 ECDH public key (Base64Url).
        /// </summary>
        public string P256dh { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the client authentication secret (Base64Url).
        /// </summary>
        public string Auth { get; set; } = string.Empty;
    }
}
