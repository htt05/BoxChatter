namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a user currently blocked by the authenticated user.
    /// </summary>
    public class BlockedUserItemResponse
    {
        /// <summary>
        /// Gets or sets the blocked user's identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the blocked user's username.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the blocked user's display name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the blocked user's optional avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the user was blocked.
        /// </summary>
        public DateTime BlockedAt { get; set; }
    }
}
