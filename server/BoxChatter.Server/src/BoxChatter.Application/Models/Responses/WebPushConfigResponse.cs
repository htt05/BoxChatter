namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Public Web Push configuration returned to authenticated clients.
    /// </summary>
    public class WebPushConfigResponse
    {
        /// <summary>
        /// Gets or sets a value indicating whether server-side Web Push is enabled and validly configured.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets the VAPID public key when Web Push is enabled; otherwise <c>null</c>.
        /// </summary>
        public string? PublicKey { get; set; }
    }
}
