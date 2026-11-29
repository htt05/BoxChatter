using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a user profile response tailored to the authenticated viewer's relationship.
    /// </summary>
    public class UserProfileResponse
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
        /// Gets or sets the optional cover image URL.
        /// </summary>
        public string? CoverUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional biography.
        /// </summary>
        public string? Bio { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user is currently online.
        /// </summary>
        public bool IsOnline { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the user was last active.
        /// </summary>
        public DateTime? LastSeen { get; set; }

        /// <summary>
        /// Gets or sets the user's total number of accepted friends.
        /// </summary>
        public int FriendsCount { get; set; }

        /// <summary>
        /// Gets or sets the number of mutual friends shared with the current viewer.
        /// </summary>
        public int MutualFriendsCount { get; set; }

        /// <summary>
        /// Gets or sets the relationship status between the viewer and this profile owner.
        /// </summary>
        public RelationshipStatus RelationshipStatus { get; set; }

        /// <summary>
        /// Gets or sets the associated friendship record identifier, if one exists.
        /// </summary>
        public Guid? FriendshipId { get; set; }
    }
}
