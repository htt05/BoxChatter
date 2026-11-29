namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a suggested friend candidate who has no existing relationship with the current user.
    /// </summary>
    public class FriendSuggestionItemResponse
    {
        /// <summary>
        /// Gets or sets the suggested user's identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the suggested user's username.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the suggested user's display name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the suggested user's optional avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the suggested user's optional biography.
        /// </summary>
        public string? Bio { get; set; }

        /// <summary>
        /// Gets or sets the number of mutual friends shared with the current user.
        /// </summary>
        public int MutualFriendsCount { get; set; }
    }
}
