using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Represents the result of attempting to reserve a new ringing call session.
    /// </summary>
    public enum CallReservationResult
    {
        /// <summary>
        /// The call session was successfully reserved.
        /// </summary>
        Reserved = 0,

        /// <summary>
        /// The caller is already participating in another call.
        /// </summary>
        CallerBusy = 1,

        /// <summary>
        /// The callee is already participating in another call.
        /// </summary>
        CalleeBusy = 2
    }

    /// <summary>
    /// Immutable snapshot of an in-memory active or ringing voice call session.
    /// </summary>
    public sealed record ActiveCallSnapshot(
        Guid CallId,
        Guid ConversationId,
        Guid CallerId,
        Guid CalleeId,
        CallStatus Status,
        string? CallerConnectionId,
        string? CalleeConnectionId,
        DateTime StartedAt,
        DateTime? AnsweredAt);

    /// <summary>
    /// Thread-safe singleton tracker for active voice calls, multi-tab claiming, and call rate limiting.
    /// </summary>
    public interface ICallTracker
    {
        /// <summary>
        /// Atomically reserves a ringing call between caller and callee if neither user is busy.
        /// </summary>
        CallReservationResult TryStartRingingSession(
            Guid callId,
            Guid conversationId,
            Guid callerId,
            Guid calleeId,
            string? callerConnectionId,
            DateTime startedAt);

        /// <summary>
        /// Atomically claims a ringing call for the first callee tab/device that answers.
        /// </summary>
        bool TryAcceptSession(
            Guid callId,
            Guid calleeId,
            string calleeConnectionId,
            out ActiveCallSnapshot? snapshot);

        /// <summary>
        /// Re-binds the SignalR connection identifier for an active participant after a reconnect.
        /// </summary>
        bool TryUpdateParticipantConnection(
            Guid userId,
            string connectionId,
            out ActiveCallSnapshot? snapshot);

        /// <summary>
        /// Removes and returns an active or ringing call session if present.
        /// </summary>
        bool TryEndSession(Guid callId, out ActiveCallSnapshot? snapshot);

        /// <summary>
        /// Retrieves the snapshot for the given call identifier, if still tracked.
        /// </summary>
        ActiveCallSnapshot? GetSessionByCallId(Guid callId);

        /// <summary>
        /// Retrieves the snapshot for the call currently involving the specified user, if any.
        /// </summary>
        ActiveCallSnapshot? GetSessionByUserId(Guid userId);

        /// <summary>
        /// Checks whether a user is allowed to initiate another call within the 1-minute window.
        /// </summary>
        bool TryConsumeStartCallPermit(Guid userId, int limitPerMinute);

        /// <summary>
        /// Checks whether a user is allowed to send another signaling packet within the 1-minute window.
        /// </summary>
        bool TryConsumeSignalingPermit(Guid userId, int limitPerMinute);
    }
}
