using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a full chat message returned in message history and real-time events.
    /// </summary>
    public class MessageResponse
    {
        /// <summary>
        /// Gets or sets the message identifier (UUIDv7).
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the parent conversation identifier.
        /// </summary>
        public Guid ConversationId { get; set; }

        /// <summary>
        /// Gets or sets the sender summary.
        /// </summary>
        public MessageSenderResponse Sender { get; set; } = null!;

        /// <summary>
        /// Gets or sets the text content or attachment file name (null if recalled).
        /// </summary>
        public string? Content { get; set; }

        /// <summary>
        /// Gets or sets the optional media or file URL (null if recalled).
        /// </summary>
        public string? MediaUrl { get; set; }

        /// <summary>
        /// Gets or sets the message content type.
        /// </summary>
        public MessageType MessageType { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the message has been recalled.
        /// </summary>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the message was recalled, if applicable.
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the message was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the summary of the message this message replies to, if any.
        /// </summary>
        public ReplyMessageSummaryResponse? ReplyToMessage { get; set; }

        /// <summary>
        /// Gets or sets the voice call summary metadata when <see cref="MessageType"/> is <see cref="MessageType.Call"/>.
        /// </summary>
        public CallMessageSummaryResponse? Call { get; set; }
    }
}
