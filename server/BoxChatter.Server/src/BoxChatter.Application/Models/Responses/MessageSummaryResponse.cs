using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a lightweight preview of the latest message in a conversation list item.
    /// </summary>
    public class MessageSummaryResponse
    {
        /// <summary>
        /// Gets or sets the message identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the sender's user identifier.
        /// </summary>
        public Guid SenderId { get; set; }

        /// <summary>
        /// Gets or sets the sender's display full name.
        /// </summary>
        public string SenderName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the message text snippet (or null when recalled).
        /// </summary>
        public string? Content { get; set; }

        /// <summary>
        /// Gets or sets the type of the message.
        /// </summary>
        public MessageType MessageType { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the message has been recalled.
        /// </summary>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the UTC creation timestamp of the message.
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
