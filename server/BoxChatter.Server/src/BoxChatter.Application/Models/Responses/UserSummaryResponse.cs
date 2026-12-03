namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a public summary of a user's profile and status.
    /// </summary>
    public class UserSummaryResponse
    {
        /// <summary>
        /// Gets or sets the unique user identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the lowercase username.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the lowercase email address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the user's full name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional cover image URL.
        /// </summary>
        public string? CoverUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional biography.
        /// </summary>
        public string? Bio { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user is online.
        /// </summary>
        public bool IsOnline { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this account is an AI chatbot.
        /// </summary>
        public bool IsBot { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the user was last active.
        /// </summary>
        public DateTime? LastSeen { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the account was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
