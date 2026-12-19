using BoxChatter.Domain.Enums;

namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a message sent inside a conversation.
    /// </summary>
    public class Message : BaseEntity
    {
        /// <summary>
        /// Gets or sets the conversation identifier.
        /// </summary>
        public Guid ConversationId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the user who sent the message.
        /// </summary>
        public Guid SenderId { get; set; }

        /// <summary>
        /// Gets or sets the optional text content or file display name of the message.
        /// </summary>
        public string? Content { get; set; }

        /// <summary>
        /// Gets or sets the optional attached media or file URL.
        /// </summary>
        public string? MediaUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional storage public identifier for the attached media or file.
        /// </summary>
        public string? MediaPublicId { get; set; }

        /// <summary>
        /// Gets or sets the type of the message.
        /// </summary>
        public MessageType MessageType { get; set; } = MessageType.Text;

        /// <summary>
        /// Gets or sets a value indicating whether this message has been recalled/deleted by its sender.
        /// </summary>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the message was recalled/deleted.
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Gets or sets the optional identifier of the message this message replies to.
        /// </summary>
        public Guid? ReplyToMessageId { get; set; }

        /// <summary>
        /// Gets or sets the optional identifier of the associated voice call record.
        /// </summary>
        public Guid? CallId { get; set; }

        /// <summary>
        /// Gets or sets the navigation property to the parent conversation.
        /// </summary>
        public Conversation Conversation { get; set; } = null!;

        /// <summary>
        /// Gets or sets the navigation property to the sender user.
        /// </summary>
        public User Sender { get; set; } = null!;

        /// <summary>
        /// Gets or sets the optional navigation property to the replied message.
        /// </summary>
        public Message? ReplyToMessage { get; set; }

        /// <summary>
        /// Gets or sets the optional navigation property to the associated voice call.
        /// </summary>
        public Call? Call { get; set; }
    }
}
