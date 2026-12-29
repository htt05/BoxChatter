using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines business operations for 1-1 WebRTC voice call lifecycle, signaling authorization, and ICE credentials.
    /// </summary>
    public interface ICallService
    {
        /// <summary>
        /// Generates STUN/TURN ICE server configuration with short-lived credentials for the authenticated user.
        /// </summary>
        IceServersResponse GetIceServers(Guid currentUserId);

        /// <summary>
        /// Generates STUN/TURN ICE server configuration asynchronously, preferring Cloudflare Realtime TURN when configured.
        /// </summary>
        Task<IceServersResponse> GetIceServersAsync(Guid currentUserId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a call session for an authorized caller or callee.
        /// </summary>
        Task<CallSessionResponse> GetCallByIdAsync(Guid currentUserId, Guid callId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns the currently ringing incoming call for the specified callee, if one exists.
        /// </summary>
        Task<CallSessionResponse?> GetPendingIncomingCallAsync(Guid calleeId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Starts a new ringing 1-1 voice call within a direct conversation.
        /// </summary>
        Task<CallSessionResponse> StartCallAsync(
            Guid callerId,
            Guid conversationId,
            string? callerConnectionId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Accepts a ringing call for the first callee tab/device that answers.
        /// </summary>
        Task<CallSessionResponse> AcceptCallAsync(
            Guid calleeId,
            Guid callId,
            string calleeConnectionId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Rejects a ringing incoming call on behalf of the callee.
        /// </summary>
        Task<CallSessionResponse> RejectCallAsync(
            Guid calleeId,
            Guid callId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Rejects a ringing incoming call using a short-lived HMAC token from a Web Push notification action.
        /// </summary>
        Task<CallSessionResponse> RejectCallByPushTokenAsync(
            Guid callId,
            string token,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Cancels a ringing call initiated by the caller.
        /// </summary>
        Task<CallSessionResponse> CancelCallAsync(
            Guid callerId,
            Guid callId,
            CallEndReason reason = CallEndReason.CallerCancelled,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Ends an active call on behalf of either participant.
        /// </summary>
        Task<CallSessionResponse> EndCallAsync(
            Guid userId,
            Guid callId,
            CallEndReason reason = CallEndReason.NormalHangup,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Marks an unanswered ringing call as <c>Missed</c> when the server timeout fires.
        /// </summary>
        Task HandleRingingTimeoutAsync(Guid callId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Handles termination of an active call when a participant fails to reconnect within the grace window.
        /// </summary>
        Task HandleDisconnectGraceTimeoutAsync(Guid callId, Guid disconnectedUserId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Ends an active call that reached the server maximum duration safety cap.
        /// </summary>
        Task HandleMaxDurationTimeoutAsync(Guid callId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the tracked SignalR connection when a user in an active call reconnects.
        /// </summary>
        void HandleUserReconnected(Guid userId, string connectionId);

        /// <summary>
        /// Handles SignalR disconnect events for users currently in a ringing or active call.
        /// </summary>
        Task HandleUserDisconnectedAsync(Guid userId, string connectionId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Validates and relays a WebRTC SDP offer from one participant to the other.
        /// </summary>
        Task RelayOfferAsync(Guid senderId, Guid callId, string sdp, CancellationToken cancellationToken = default);

        /// <summary>
        /// Validates and relays a WebRTC SDP answer from one participant to the other.
        /// </summary>
        Task RelayAnswerAsync(Guid senderId, Guid callId, string sdp, CancellationToken cancellationToken = default);

        /// <summary>
        /// Validates and relays a WebRTC ICE candidate from one participant to the other.
        /// </summary>
        Task RelayIceCandidateAsync(Guid senderId, Guid callId, string candidate, CancellationToken cancellationToken = default);
    }
}
