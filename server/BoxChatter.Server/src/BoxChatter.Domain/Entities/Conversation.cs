using BoxChatter.Domain.Enums;

namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a direct or group chat conversation.
    /// </summary>
    public class Conversation : BaseEntity
    {
        /// <summary>
        /// Gets or sets the conversation type (<see cref="ConversationType.Direct"/> or <see cref="ConversationType.Group"/>).
        /// </summary>
        public ConversationType Type { get; set; }

        /// <summary>
        /// Gets or sets the optional group conversation name (null for direct conversations).
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the optional group avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional shared hex theme color for this conversation (e.g., <c>#3b82f6</c>).
        /// </summary>
        public string? ThemeColor { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the latest message in this conversation for fast list previews.
        /// </summary>
        public Guid? LastMessageId { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the conversation was last updated (used for sorting).
        /// </summary>
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the navigation property to the latest message.
        /// </summary>
        public Message? LastMessage { get; set; }

        /// <summary>
        /// Gets or sets the collection of participants in this conversation.
        /// </summary>
        public ICollection<ConversationParticipant> Participants { get; set; } = new List<ConversationParticipant>();

        /// <summary>
        /// Gets or sets the collection of messages belonging to this conversation.
        /// </summary>
        public ICollection<Message> Messages { get; set; } = new List<Message>();
    }
}
