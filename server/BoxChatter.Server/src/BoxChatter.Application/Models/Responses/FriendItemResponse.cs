namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a confirmed friend entry with online status and mutual friend count.
    /// </summary>
    public class FriendItemResponse
    {
        /// <summary>
        /// Gets or sets the friend's user identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the friend's username.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the friend's full name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the friend's optional avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the friend's optional biography.
        /// </summary>
        public string? Bio { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the friend is currently online.
        /// </summary>
        public bool IsOnline { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the friend was last seen.
        /// </summary>
        public DateTime? LastSeen { get; set; }

        /// <summary>
        /// Gets or sets the number of mutual friends shared with the current user.
        /// </summary>
        public int MutualFriendsCount { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the friendship was accepted.
        /// </summary>
        public DateTime FriendsSince { get; set; }
    }
}
