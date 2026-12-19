using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Lightweight summary of a voice call embedded inside a <see cref="MessageResponse"/> of type <see cref="MessageType.Call"/>.
    /// </summary>
    public class CallMessageSummaryResponse
    {
        /// <summary>
        /// Gets or sets the call identifier.
        /// </summary>
        public Guid CallId { get; set; }

        /// <summary>
        /// Gets or sets the caller user identifier.
        /// </summary>
        public Guid CallerId { get; set; }

        /// <summary>
        /// Gets or sets the callee user identifier.
        /// </summary>
        public Guid CalleeId { get; set; }

        /// <summary>
        /// Gets or sets the final status of the call.
        /// </summary>
        public CallStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the reason the call ended.
        /// </summary>
        public CallEndReason EndReason { get; set; }

        /// <summary>
        /// Gets or sets the talk duration in seconds.
        /// </summary>
        public int DurationSeconds { get; set; }
    }
}
