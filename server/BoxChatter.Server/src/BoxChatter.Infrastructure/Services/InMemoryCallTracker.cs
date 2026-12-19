using System.Collections.Concurrent;
using BoxChatter.Application.Interfaces;
using BoxChatter.Domain.Enums;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Thread-safe in-memory implementation of <see cref="ICallTracker"/> for single-instance voice call state.
    /// </summary>
    public sealed class InMemoryCallTracker : ICallTracker
    {
        private static readonly TimeSpan _rateLimitWindow = TimeSpan.FromMinutes(1);

        private readonly object _stateLock = new();
        private readonly Dictionary<Guid, ActiveCallSnapshot> _callsById = new();
        private readonly Dictionary<Guid, Guid> _activeCallByUser = new();
        private readonly ConcurrentDictionary<Guid, Queue<DateTime>> _startCallWindows = new();
        private readonly ConcurrentDictionary<Guid, Queue<DateTime>> _signalingWindows = new();

        /// <inheritdoc />
        public CallReservationResult TryStartRingingSession(
            Guid callId,
            Guid conversationId,
            Guid callerId,
            Guid calleeId,
            string? callerConnectionId,
            DateTime startedAt)
        {
            lock (_stateLock)
            {
                if (_activeCallByUser.ContainsKey(callerId))
                {
                    return CallReservationResult.CallerBusy;
                }

                if (_activeCallByUser.ContainsKey(calleeId))
                {
                    return CallReservationResult.CalleeBusy;
                }

                var snapshot = new ActiveCallSnapshot(
                    callId,
                    conversationId,
                    callerId,
                    calleeId,
                    CallStatus.Ringing,
                    callerConnectionId,
                    null,
                    startedAt,
                    null);

                _callsById[callId] = snapshot;
                _activeCallByUser[callerId] = callId;
                _activeCallByUser[calleeId] = callId;
                return CallReservationResult.Reserved;
            }
        }

        /// <inheritdoc />
        public bool TryAcceptSession(
            Guid callId,
            Guid calleeId,
            string calleeConnectionId,
            out ActiveCallSnapshot? snapshot)
        {
            lock (_stateLock)
            {
                if (!_callsById.TryGetValue(callId, out var existing)
                    || existing.CalleeId != calleeId
                    || existing.Status != CallStatus.Ringing)
                {
                    snapshot = null;
                    return false;
                }

                var updated = existing with
                {
                    Status = CallStatus.Active,
                    CalleeConnectionId = calleeConnectionId,
                    AnsweredAt = DateTime.UtcNow
                };

                _callsById[callId] = updated;
                snapshot = updated;
                return true;
            }
        }

        /// <inheritdoc />
        public bool TryUpdateParticipantConnection(
            Guid userId,
            string connectionId,
            out ActiveCallSnapshot? snapshot)
        {
            lock (_stateLock)
            {
                if (!_activeCallByUser.TryGetValue(userId, out var callId)
                    || !_callsById.TryGetValue(callId, out var existing))
                {
                    snapshot = null;
                    return false;
                }

                var updated = existing;
                if (existing.CallerId == userId)
                {
                    updated = existing with { CallerConnectionId = connectionId };
                }
                else if (existing.CalleeId == userId && existing.Status == CallStatus.Active)
                {
                    updated = existing with { CalleeConnectionId = connectionId };
                }

                _callsById[callId] = updated;
                snapshot = updated;
                return true;
            }
        }

        /// <inheritdoc />
        public bool TryEndSession(Guid callId, out ActiveCallSnapshot? snapshot)
        {
            lock (_stateLock)
            {
                if (!_callsById.Remove(callId, out var existing))
                {
                    snapshot = null;
                    return false;
                }

                if (_activeCallByUser.TryGetValue(existing.CallerId, out var callerCall) && callerCall == callId)
                {
                    _activeCallByUser.Remove(existing.CallerId);
                }

                if (_activeCallByUser.TryGetValue(existing.CalleeId, out var calleeCall) && calleeCall == callId)
                {
                    _activeCallByUser.Remove(existing.CalleeId);
                }

                snapshot = existing;
                return true;
            }
        }

        /// <inheritdoc />
        public ActiveCallSnapshot? GetSessionByCallId(Guid callId)
        {
            lock (_stateLock)
            {
                return _callsById.TryGetValue(callId, out var snapshot) ? snapshot : null;
            }
        }

        /// <inheritdoc />
        public ActiveCallSnapshot? GetSessionByUserId(Guid userId)
        {
            lock (_stateLock)
            {
                if (!_activeCallByUser.TryGetValue(userId, out var callId))
                {
                    return null;
                }

                return _callsById.TryGetValue(callId, out var snapshot) ? snapshot : null;
            }
        }

        /// <inheritdoc />
        public bool TryConsumeStartCallPermit(Guid userId, int limitPerMinute)
        {
            return TryConsumePermit(_startCallWindows, userId, Math.Max(1, limitPerMinute));
        }

        /// <inheritdoc />
        public bool TryConsumeSignalingPermit(Guid userId, int limitPerMinute)
        {
            return TryConsumePermit(_signalingWindows, userId, Math.Max(1, limitPerMinute));
        }

        private static bool TryConsumePermit(
            ConcurrentDictionary<Guid, Queue<DateTime>> windows,
            Guid userId,
            int limit)
        {
            var queue = windows.GetOrAdd(userId, _ => new Queue<DateTime>());
            var now = DateTime.UtcNow;
            var cutoff = now - _rateLimitWindow;

            lock (queue)
            {
                while (queue.Count > 0 && queue.Peek() < cutoff)
                {
                    queue.Dequeue();
                }

                if (queue.Count >= limit)
                {
                    return false;
                }

                queue.Enqueue(now);
                return true;
            }
        }
    }
}
