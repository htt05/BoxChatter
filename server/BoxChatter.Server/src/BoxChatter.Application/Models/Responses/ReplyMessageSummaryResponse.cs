using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a lightweight preview of the original message referenced by a reply.
    /// </summary>
    public class ReplyMessageSummaryResponse
    {
        /// <summary>
        /// Gets or sets the replied message identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the original sender's user identifier.
        /// </summary>
        public Guid SenderId { get; set; }

        /// <summary>
        /// Gets or sets the original sender's display name.
        /// </summary>
        public string SenderName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the preview text content or attachment filename (<c>null</c> when recalled).
        /// </summary>
        public string? Content { get; set; }

        /// <summary>
        /// Gets or sets the preview media URL (<c>null</c> when recalled).
        /// </summary>
        public string? MediaUrl { get; set; }

        /// <summary>
        /// Gets or sets the original message content type.
        /// </summary>
        public MessageType MessageType { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the original message has been recalled.
        /// </summary>
        public bool IsDeleted { get; set; }
    }
}
