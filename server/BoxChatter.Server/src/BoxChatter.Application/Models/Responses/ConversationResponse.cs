using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a conversation item returned to chat clients.
    /// </summary>
    public class ConversationResponse
    {
        /// <summary>
        /// Gets or sets the conversation identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the conversation type (<see cref="ConversationType.Direct"/> or <see cref="ConversationType.Group"/>).
        /// </summary>
        public ConversationType Type { get; set; }

        /// <summary>
        /// Gets or sets the raw group name (null for direct conversations).
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the raw group avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional shared hex theme color for this conversation.
        /// </summary>
        public string? ThemeColor { get; set; }

        /// <summary>
        /// Gets or sets the computed display name (counterpart's full name for direct chats, or group name).
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the computed display avatar URL (counterpart's avatar for direct chats, or group avatar).
        /// </summary>
        public string? DisplayAvatar { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the counterpart user is online (direct chats only).
        /// </summary>
        public bool IsOnline { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this direct conversation is with the AI chatbot.
        /// </summary>
        public bool IsBot { get; set; }

        /// <summary>
        /// Gets or sets the counterpart user's last seen UTC timestamp (direct chats only).
        /// </summary>
        public DateTime? LastSeen { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether messaging is disabled due to a block relationship (direct chats only).
        /// </summary>
        public bool IsBlocked { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the current user initiated the block (direct chats only).
        /// </summary>
        public bool BlockedByMe { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the current user can start a 1-1 voice call in this conversation.
        /// </summary>
        public bool CanVoiceCall { get; set; }

        /// <summary>
        /// Gets or sets the count of unread messages for the current user.
        /// </summary>
        public int UnreadCount { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp of the last activity in this conversation.
        /// </summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets the summary of the latest message in this conversation, if any.
        /// </summary>
        public MessageSummaryResponse? LastMessage { get; set; }

        /// <summary>
        /// Gets or sets the list of conversation participants including their read receipts.
        /// </summary>
        public IReadOnlyList<ConversationParticipantResponse> Participants { get; set; } =
            Array.Empty<ConversationParticipantResponse>();
    }
}
