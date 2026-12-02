namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for creating a new group conversation.
    /// </summary>
    public class CreateGroupConversationRequest
    {
        /// <summary>
        /// Gets or sets the group display name (2 to 100 characters).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the list of other participant user identifiers (minimum 2).
        /// </summary>
        public List<Guid> ParticipantIds { get; set; } = new();

        /// <summary>
        /// Gets or sets the optional uploaded avatar URL for the group.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional storage public identifier for the group avatar.
        /// </summary>
        public string? AvatarPublicId { get; set; }
    }
}
