using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for sending a message inside a conversation.
    /// </summary>
    public class SendMessageRequest
    {
        /// <summary>
        /// Gets or sets the optional text content or attachment file name.
        /// </summary>
        public string? Content { get; set; }

        /// <summary>
        /// Gets or sets the optional uploaded media or file URL.
        /// </summary>
        public string? MediaUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional storage public identifier for the attached media or file.
        /// </summary>
        public string? MediaPublicId { get; set; }

        /// <summary>
        /// Gets or sets the message content type (<see cref="MessageType.Text"/>, <see cref="MessageType.Image"/>, or <see cref="MessageType.File"/>).
        /// </summary>
        public MessageType MessageType { get; set; } = MessageType.Text;

        /// <summary>
        /// Gets or sets the optional identifier of the message being replied to.
        /// </summary>
        public Guid? ReplyToMessageId { get; set; }
    }
}
