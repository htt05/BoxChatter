namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for removing a browser Web Push subscription by its endpoint URL.
    /// </summary>
    public class RemovePushSubscriptionRequest
    {
        /// <summary>
        /// Gets or sets the push service endpoint URL to unsubscribe.
        /// </summary>
        public string Endpoint { get; set; } = string.Empty;
    }
}
