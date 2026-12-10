using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a user item returned from search queries.
    /// </summary>
    public class UserSearchItemResponse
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
        /// Gets or sets the user's display name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional biography.
        /// </summary>
        public string? Bio { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user is currently online.
        /// </summary>
        public bool IsOnline { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this account is an AI chatbot.
        /// </summary>
        public bool IsBot { get; set; }

        /// <summary>
        /// Gets or sets the relationship status relative to the searching user.
        /// </summary>
        public RelationshipStatus RelationshipStatus { get; set; }

        /// <summary>
        /// Gets or sets the associated friendship record identifier, if one exists.
        /// </summary>
        public Guid? FriendshipId { get; set; }

        /// <summary>
        /// Gets or sets the count of mutual friends shared with the searching user.
        /// </summary>
        public int MutualFriendsCount { get; set; }
    }
}
