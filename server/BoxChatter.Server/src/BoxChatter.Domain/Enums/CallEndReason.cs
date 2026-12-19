using System.Text.Json.Serialization;

namespace BoxChatter.Domain.Enums
{
    /// <summary>
    /// Defines the reason a voice call ended or failed to connect.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CallEndReason
    {
        /// <summary>
        /// The call has not ended yet.
        /// </summary>
        None = 0,

        /// <summary>
        /// One of the participants hung up normally.
        /// </summary>
        NormalHangup = 1,

        /// <summary>
        /// The caller cancelled while the call was still ringing.
        /// </summary>
        CallerCancelled = 2,

        /// <summary>
        /// The callee rejected the incoming call.
        /// </summary>
        CalleeRejected = 3,

        /// <summary>
        /// The callee did not answer within the ringing timeout window.
        /// </summary>
        NoAnswerTimeout = 4,

        /// <summary>
        /// The callee was already participating in another call.
        /// </summary>
        CalleeBusy = 5,

        /// <summary>
        /// The WebRTC connection could not be recovered after ICE restart attempts.
        /// </summary>
        ConnectionLost = 6,

        /// <summary>
        /// A participant disconnected from the signaling hub unexpectedly.
        /// </summary>
        ParticipantDisconnected = 7,

        /// <summary>
        /// Microphone permission was denied or no audio capture device was available.
        /// </summary>
        MediaPermissionDenied = 8,

        /// <summary>
        /// The call reached the server safety duration cap.
        /// </summary>
        MaxDurationReached = 9
    }
}
