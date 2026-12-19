using System.Text.Json.Serialization;

namespace BoxChatter.Domain.Enums
{
    /// <summary>
    /// Defines the lifecycle state of a 1-1 voice call.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CallStatus
    {
        /// <summary>
        /// The call has been initiated and is ringing on the callee's devices.
        /// </summary>
        Ringing = 0,

        /// <summary>
        /// The callee accepted the call and the session is active.
        /// </summary>
        Active = 1,

        /// <summary>
        /// An active call ended normally or due to disconnection/max duration.
        /// </summary>
        Ended = 2,

        /// <summary>
        /// The callee explicitly rejected the incoming call.
        /// </summary>
        Rejected = 3,

        /// <summary>
        /// The callee did not answer before the ringing timeout expired.
        /// </summary>
        Missed = 4,

        /// <summary>
        /// The caller cancelled the call before the callee answered.
        /// </summary>
        Cancelled = 5,

        /// <summary>
        /// The call could not be placed because the callee was already in another call.
        /// </summary>
        Busy = 6,

        /// <summary>
        /// The call failed due to media permission or connection errors.
        /// </summary>
        Failed = 7
    }
}
