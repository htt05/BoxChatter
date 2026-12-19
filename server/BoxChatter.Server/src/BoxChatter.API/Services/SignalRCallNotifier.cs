using BoxChatter.API.Hubs;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using Microsoft.AspNetCore.SignalR;

namespace BoxChatter.API.Services
{
    /// <summary>
    /// SignalR-backed implementation of <see cref="ICallNotifier"/> targeting <see cref="ChatterHub"/>.
    /// </summary>
    public sealed class SignalRCallNotifier : ICallNotifier
    {
        private readonly IHubContext<ChatterHub> _hubContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="SignalRCallNotifier"/> class.
        /// </summary>
        public SignalRCallNotifier(IHubContext<ChatterHub> hubContext)
        {
            _hubContext = hubContext;
        }

        /// <inheritdoc />
        public Task NotifyIncomingCallAsync(Guid calleeId, CallSessionResponse call, CancellationToken cancellationToken = default)
        {
            return _hubContext.Clients.Group(ChatterHub.GetUserGroup(calleeId))
                .SendAsync("IncomingCall", call, cancellationToken);
        }

        /// <inheritdoc />
        public Task NotifyCallAcceptedAsync(Guid callerId, CallSessionResponse call, CancellationToken cancellationToken = default)
        {
            return _hubContext.Clients.Group(ChatterHub.GetUserGroup(callerId))
                .SendAsync("CallAccepted", call, cancellationToken);
        }

        /// <inheritdoc />
        public Task NotifyCallAnsweredElsewhereAsync(
            Guid calleeId,
            Guid callId,
            string? answeredConnectionId,
            CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrWhiteSpace(answeredConnectionId))
            {
                return _hubContext.Clients.GroupExcept(ChatterHub.GetUserGroup(calleeId), [answeredConnectionId])
                    .SendAsync("CallAnsweredElsewhere", callId, cancellationToken);
            }

            return _hubContext.Clients.Group(ChatterHub.GetUserGroup(calleeId))
                .SendAsync("CallAnsweredElsewhere", callId, cancellationToken);
        }

        /// <inheritdoc />
        public Task NotifyCallRejectedAsync(IEnumerable<Guid> userIds, CallSessionResponse call, CancellationToken cancellationToken = default)
        {
            return SendToUsersAsync(userIds, "CallRejected", call, cancellationToken);
        }

        /// <inheritdoc />
        public Task NotifyCallCancelledAsync(IEnumerable<Guid> userIds, CallSessionResponse call, CancellationToken cancellationToken = default)
        {
            return SendToUsersAsync(userIds, "CallCancelled", call, cancellationToken);
        }

        /// <inheritdoc />
        public Task NotifyCallEndedAsync(IEnumerable<Guid> userIds, CallSessionResponse call, CancellationToken cancellationToken = default)
        {
            return SendToUsersAsync(userIds, "CallEnded", call, cancellationToken);
        }

        /// <inheritdoc />
        public Task NotifyCallMissedAsync(IEnumerable<Guid> userIds, CallSessionResponse call, CancellationToken cancellationToken = default)
        {
            return SendToUsersAsync(userIds, "CallMissed", call, cancellationToken);
        }

        /// <inheritdoc />
        public Task NotifyCallBusyAsync(Guid callerId, CallSessionResponse call, CancellationToken cancellationToken = default)
        {
            return _hubContext.Clients.Group(ChatterHub.GetUserGroup(callerId))
                .SendAsync("CallBusy", call, cancellationToken);
        }

        /// <inheritdoc />
        public Task RelayOfferAsync(
            Guid targetUserId,
            string? targetConnectionId,
            Guid callId,
            string sdp,
            CancellationToken cancellationToken = default)
        {
            return SendToTargetAsync(targetUserId, targetConnectionId, "ReceiveOffer", callId, sdp, cancellationToken);
        }

        /// <inheritdoc />
        public Task RelayAnswerAsync(
            Guid targetUserId,
            string? targetConnectionId,
            Guid callId,
            string sdp,
            CancellationToken cancellationToken = default)
        {
            return SendToTargetAsync(targetUserId, targetConnectionId, "ReceiveAnswer", callId, sdp, cancellationToken);
        }

        /// <inheritdoc />
        public Task RelayIceCandidateAsync(
            Guid targetUserId,
            string? targetConnectionId,
            Guid callId,
            string candidate,
            CancellationToken cancellationToken = default)
        {
            return SendToTargetAsync(targetUserId, targetConnectionId, "ReceiveIceCandidate", callId, candidate, cancellationToken);
        }

        private Task SendToUsersAsync(
            IEnumerable<Guid> userIds,
            string eventName,
            CallSessionResponse call,
            CancellationToken cancellationToken)
        {
            var groups = userIds.Distinct().Select(ChatterHub.GetUserGroup).ToList();
            if (groups.Count == 0)
            {
                return Task.CompletedTask;
            }

            return _hubContext.Clients.Groups(groups).SendAsync(eventName, call, cancellationToken);
        }

        private Task SendToTargetAsync(
            Guid targetUserId,
            string? targetConnectionId,
            string eventName,
            Guid callId,
            string payload,
            CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(targetConnectionId))
            {
                return _hubContext.Clients.Client(targetConnectionId)
                    .SendAsync(eventName, callId, payload, cancellationToken);
            }

            return _hubContext.Clients.Group(ChatterHub.GetUserGroup(targetUserId))
                .SendAsync(eventName, callId, payload, cancellationToken);
        }
    }
}
