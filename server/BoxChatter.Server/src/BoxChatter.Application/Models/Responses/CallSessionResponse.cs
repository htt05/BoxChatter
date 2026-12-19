using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents the state and participants of a 1-1 voice call session.
    /// </summary>
    public class CallSessionResponse
    {
        /// <summary>
        /// Gets or sets the call identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the parent direct conversation identifier.
        /// </summary>
        public Guid ConversationId { get; set; }

        /// <summary>
        /// Gets or sets the caller summary.
        /// </summary>
        public MessageSenderResponse Caller { get; set; } = null!;

        /// <summary>
        /// Gets or sets the callee summary.
        /// </summary>
        public MessageSenderResponse Callee { get; set; } = null!;

        /// <summary>
        /// Gets or sets the current or final call status.
        /// </summary>
        public CallStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the reason the call ended, if applicable.
        /// </summary>
        public CallEndReason EndReason { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the call started ringing.
        /// </summary>
        public DateTime StartedAt { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the call was answered.
        /// </summary>
        public DateTime? AnsweredAt { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the call ended.
        /// </summary>
        public DateTime? EndedAt { get; set; }

        /// <summary>
        /// Gets or sets the talk duration in seconds.
        /// </summary>
        public int DurationSeconds { get; set; }
    }
}
