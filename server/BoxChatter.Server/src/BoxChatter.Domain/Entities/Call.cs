using BoxChatter.Domain.Enums;

namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a 1-1 voice call record within a direct conversation.
    /// </summary>
    public class Call : BaseEntity
    {
        /// <summary>
        /// Gets or sets the parent direct conversation identifier.
        /// </summary>
        public Guid ConversationId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the user who initiated the call.
        /// </summary>
        public Guid CallerId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the user who received the call.
        /// </summary>
        public Guid CalleeId { get; set; }

        /// <summary>
        /// Gets or sets the current or final status of the call.
        /// </summary>
        public CallStatus Status { get; set; } = CallStatus.Ringing;

        /// <summary>
        /// Gets or sets the reason the call ended, if applicable.
        /// </summary>
        public CallEndReason EndReason { get; set; } = CallEndReason.None;

        /// <summary>
        /// Gets or sets the UTC timestamp when the call started ringing.
        /// </summary>
        public DateTime StartedAt { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the callee answered the call.
        /// </summary>
        public DateTime? AnsweredAt { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the call ended.
        /// </summary>
        public DateTime? EndedAt { get; set; }

        /// <summary>
        /// Gets or sets the talk duration in seconds after the call was answered.
        /// </summary>
        public int DurationSeconds { get; set; }

        /// <summary>
        /// Gets or sets the navigation property to the parent conversation.
        /// </summary>
        public Conversation Conversation { get; set; } = null!;

        /// <summary>
        /// Gets or sets the navigation property to the caller user.
        /// </summary>
        public User Caller { get; set; } = null!;

        /// <summary>
        /// Gets or sets the navigation property to the callee user.
        /// </summary>
        public User Callee { get; set; } = null!;
    }
}
