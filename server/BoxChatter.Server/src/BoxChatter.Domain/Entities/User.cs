namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a registered user account in BoxChatter.
    /// </summary>
    public class User : BaseEntity
    {
        /// <summary>
        /// Gets or sets the unique lowercase username (letters, digits, underscores).
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the unique lowercase email address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the BCrypt password hash.
        /// </summary>
        public string PasswordHash { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the user's display full name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional profile avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional storage public ID for the user's avatar.
        /// </summary>
        public string? AvatarPublicId { get; set; }

        /// <summary>
        /// Gets or sets the optional profile cover image URL.
        /// </summary>
        public string? CoverUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional storage public ID for the user's cover image.
        /// </summary>
        public string? CoverPublicId { get; set; }

        /// <summary>
        /// Gets or sets the optional user biography.
        /// </summary>
        public string? Bio { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user is currently online.
        /// </summary>
        public bool IsOnline { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this account represents an AI chatbot assistant.
        /// </summary>
        public bool IsBot { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the user was last active.
        /// </summary>
        public DateTime? LastSeen { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user is soft-deleted.
        /// </summary>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the user was soft-deleted.
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Gets or sets the collection of refresh tokens issued to this user.
        /// </summary>
        public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();

        /// <summary>
        /// Gets or sets the collection of friendship records initiated by this user.
        /// </summary>
        public ICollection<Friendship> SentFriendRequests { get; set; } = new List<Friendship>();

        /// <summary>
        /// Gets or sets the collection of friendship records addressed to this user.
        /// </summary>
        public ICollection<Friendship> ReceivedFriendRequests { get; set; } = new List<Friendship>();
    }
}
