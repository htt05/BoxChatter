using System.ComponentModel.DataAnnotations.Schema;

namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a hashed refresh token used for session rotation and revocation.
    /// </summary>
    public class RefreshToken : BaseEntity
    {
        /// <summary>
        /// Gets or sets the identifier of the user who owns this refresh token.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Gets or sets the SHA-256 hex hash of the raw refresh token.
        /// </summary>
        public string TokenHash { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the UTC expiration timestamp of the refresh token.
        /// </summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the token was revoked, if applicable.
        /// </summary>
        public DateTime? RevokedAt { get; set; }

        /// <summary>
        /// Gets or sets the hash of the replacement token generated during rotation.
        /// </summary>
        public string? ReplacedByTokenHash { get; set; }

        /// <summary>
        /// Gets or sets the client IP address from which this token was created.
        /// </summary>
        public string? CreatedByIp { get; set; }

        /// <summary>
        /// Gets or sets the user associated with this refresh token.
        /// </summary>
        public User User { get; set; } = null!;

        /// <summary>
        /// Gets a value indicating whether the token has passed its expiration timestamp.
        /// </summary>
        [NotMapped]
        public bool IsExpired => DateTime.UtcNow >= ExpiresAt;

        /// <summary>
        /// Gets a value indicating whether the token has been revoked.
        /// </summary>
        [NotMapped]
        public bool IsRevoked => RevokedAt != null;

        /// <summary>
        /// Gets a value indicating whether the token is currently active and usable.
        /// </summary>
        [NotMapped]
        public bool IsActive => !IsRevoked && !IsExpired;
    }
}
