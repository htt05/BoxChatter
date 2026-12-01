namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a pending incoming or outgoing friend request.
    /// </summary>
    public class FriendRequestItemResponse
    {
        /// <summary>
        /// Gets or sets the friendship request record identifier.
        /// </summary>
        public Guid RequestId { get; set; }

        /// <summary>
        /// Gets or sets the counterpart user's identifier.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Gets or sets the counterpart user's username.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the counterpart user's display name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the counterpart user's optional avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the number of mutual friends shared with the current user.
        /// </summary>
        public int MutualFriendsCount { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the request was sent.
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
