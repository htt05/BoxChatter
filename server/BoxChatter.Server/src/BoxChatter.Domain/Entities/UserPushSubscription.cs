namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a browser/device Web Push subscription associated with a user account.
    /// </summary>
    public class UserPushSubscription : BaseEntity
    {
        /// <summary>
        /// Gets or sets the owner user identifier.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Gets or sets the push service endpoint URL.
        /// </summary>
        public string Endpoint { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the lowercase SHA-256 hex digest of <see cref="Endpoint"/> for unique indexing.
        /// </summary>
        public string EndpointHash { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the client P-256 ECDH public key (Base64Url).
        /// </summary>
        public string P256dh { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the client authentication secret (Base64Url).
        /// </summary>
        public string Auth { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional truncated User-Agent string of the subscribed browser/device.
        /// </summary>
        public string? UserAgent { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when this subscription was last created or updated.
        /// </summary>
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the UTC timestamp when a push notification was last dispatched to this endpoint.
        /// </summary>
        public DateTime? LastUsedAt { get; set; }

        /// <summary>
        /// Gets or sets the navigation reference to the owning user.
        /// </summary>
        public User User { get; set; } = null!;
    }
}
