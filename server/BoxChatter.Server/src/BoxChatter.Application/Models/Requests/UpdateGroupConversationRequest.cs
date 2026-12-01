namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for updating a group conversation's name or avatar.
    /// </summary>
    public class UpdateGroupConversationRequest
    {
        /// <summary>
        /// Gets or sets the updated group display name (2 to 100 characters).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional updated avatar URL for the group.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional storage public identifier for the updated group avatar.
        /// </summary>
        public string? AvatarPublicId { get; set; }
    }
}
