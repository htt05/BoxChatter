using BoxChatter.Domain.Enums;

namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a user's membership and read state within a conversation.
    /// </summary>
    public class ConversationParticipant
    {
        /// <summary>
        /// Gets or sets the conversation identifier.
        /// </summary>
        public Guid ConversationId { get; set; }

        /// <summary>
        /// Gets or sets the participant user identifier.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Gets or sets the participant's role within the conversation.
        /// </summary>
        public ParticipantRole Role { get; set; } = ParticipantRole.Member;

        /// <summary>
        /// Gets or sets the UTC timestamp when the user joined the conversation.
        /// </summary>
        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the identifier of the last message read by this participant.
        /// </summary>
        public Guid? LastReadMessageId { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp of the last read message for calculating unread counts.
        /// </summary>
        public DateTime? LastReadAt { get; set; }

        /// <summary>
        /// Gets or sets the navigation property to the conversation.
        /// </summary>
        public Conversation Conversation { get; set; } = null!;

        /// <summary>
        /// Gets or sets the navigation property to the participant user.
        /// </summary>
        public User User { get; set; } = null!;

        /// <summary>
        /// Gets or sets the navigation property to the last read message.
        /// </summary>
        public Message? LastReadMessage { get; set; }
    }
}
