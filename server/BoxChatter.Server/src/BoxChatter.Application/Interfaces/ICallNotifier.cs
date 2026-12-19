using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Broadcasts real-time voice call lifecycle and WebRTC signaling events over SignalR.
    /// </summary>
    public interface ICallNotifier
    {
        /// <summary>
        /// Notifies all active tabs/devices of the callee about an incoming call.
        /// </summary>
        Task NotifyIncomingCallAsync(Guid calleeId, CallSessionResponse call, CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies the caller that the callee accepted the call.
        /// </summary>
        Task NotifyCallAcceptedAsync(Guid callerId, CallSessionResponse call, CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies other tabs/devices of the callee that the call was answered elsewhere.
        /// </summary>
        Task NotifyCallAnsweredElsewhereAsync(
            Guid calleeId,
            Guid callId,
            string? answeredConnectionId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies both participants that the call was rejected.
        /// </summary>
        Task NotifyCallRejectedAsync(IEnumerable<Guid> userIds, CallSessionResponse call, CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies both participants that the call was cancelled before being answered.
        /// </summary>
        Task NotifyCallCancelledAsync(IEnumerable<Guid> userIds, CallSessionResponse call, CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies both participants that an active call ended.
        /// </summary>
        Task NotifyCallEndedAsync(IEnumerable<Guid> userIds, CallSessionResponse call, CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies both participants that the call timed out as missed.
        /// </summary>
        Task NotifyCallMissedAsync(IEnumerable<Guid> userIds, CallSessionResponse call, CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies the caller that the callee is busy in another call.
        /// </summary>
        Task NotifyCallBusyAsync(Guid callerId, CallSessionResponse call, CancellationToken cancellationToken = default);

        /// <summary>
        /// Relays a WebRTC SDP offer to the target peer connection or user group.
        /// </summary>
        Task RelayOfferAsync(Guid targetUserId, string? targetConnectionId, Guid callId, string sdp, CancellationToken cancellationToken = default);

        /// <summary>
        /// Relays a WebRTC SDP answer to the target peer connection or user group.
        /// </summary>
        Task RelayAnswerAsync(Guid targetUserId, string? targetConnectionId, Guid callId, string sdp, CancellationToken cancellationToken = default);

        /// <summary>
        /// Relays a WebRTC ICE candidate to the target peer connection or user group.
        /// </summary>
        Task RelayIceCandidateAsync(Guid targetUserId, string? targetConnectionId, Guid callId, string candidate, CancellationToken cancellationToken = default);
    }
}
