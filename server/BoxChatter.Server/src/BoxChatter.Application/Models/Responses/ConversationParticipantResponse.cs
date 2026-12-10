using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a participant within a conversation along with presence and read state.
    /// </summary>
    public class ConversationParticipantResponse
    {
        /// <summary>
        /// Gets or sets the participant's user identifier.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Gets or sets the participant's username.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the participant's full name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the participant's avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the participant's role in the conversation.
        /// </summary>
        public ParticipantRole Role { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the participant is currently online.
        /// </summary>
        public bool IsOnline { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the participant is an AI chatbot.
        /// </summary>
        public bool IsBot { get; set; }

        /// <summary>
        /// Gets or sets the participant's last seen UTC timestamp.
        /// </summary>
        public DateTime? LastSeen { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the participant joined the conversation.
        /// </summary>
        public DateTime JoinedAt { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the latest message read by this participant.
        /// </summary>
        public Guid? LastReadMessageId { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when this participant last read the conversation.
        /// </summary>
        public DateTime? LastReadAt { get; set; }
    }
}
