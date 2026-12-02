using System.Collections.Concurrent;
using BoxChatter.Application.Interfaces;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Thread-safe in-memory implementation of <see cref="IPresenceTracker"/> supporting multi-tab connections per user.
    /// </summary>
    public sealed class InMemoryPresenceTracker : IPresenceTracker
    {
        private readonly ConcurrentDictionary<Guid, HashSet<string>> _onlineUsers = new();

        /// <inheritdoc />
        public bool UserConnected(Guid userId, string connectionId)
        {
            if (string.IsNullOrWhiteSpace(connectionId))
            {
                return false;
            }

            var isFirstConnection = false;

            while (true)
            {
                var connections = _onlineUsers.GetOrAdd(userId, _ => new HashSet<string>(StringComparer.Ordinal));
                lock (connections)
                {
                    // Ensure this HashSet is still the active entry in the dictionary (not concurrently removed)
                    if (!_onlineUsers.TryGetValue(userId, out var current) || !ReferenceEquals(current, connections))
                    {
                        continue;
                    }

                    isFirstConnection = connections.Count == 0;
                    connections.Add(connectionId);
                    return isFirstConnection;
                }
            }
        }

        /// <inheritdoc />
        public bool UserDisconnected(Guid userId, string connectionId)
        {
            if (string.IsNullOrWhiteSpace(connectionId) || !_onlineUsers.TryGetValue(userId, out var connections))
            {
                return false;
            }

            lock (connections)
            {
                if (!connections.Remove(connectionId))
                {
                    return false;
                }

                if (connections.Count == 0)
                {
                    _onlineUsers.TryRemove(new KeyValuePair<Guid, HashSet<string>>(userId, connections));
                    return true;
                }

                return false;
            }
        }

        /// <inheritdoc />
        public IReadOnlyCollection<Guid> GetOnlineUsers(IEnumerable<Guid> userIds)
        {
            var result = new List<Guid>();

            foreach (var userId in userIds.Distinct())
            {
                if (IsOnline(userId))
                {
                    result.Add(userId);
                }
            }

            return result;
        }

        /// <inheritdoc />
        public bool IsOnline(Guid userId)
        {
            if (!_onlineUsers.TryGetValue(userId, out var connections))
            {
                return false;
            }

            lock (connections)
            {
                return connections.Count > 0;
            }
        }

        /// <inheritdoc />
        public bool ClearUserConnections(Guid userId)
        {
            if (!_onlineUsers.TryGetValue(userId, out var connections))
            {
                return false;
            }

            lock (connections)
            {
                var hadConnections = connections.Count > 0;
                connections.Clear();
                _onlineUsers.TryRemove(new KeyValuePair<Guid, HashSet<string>>(userId, connections));
                return hadConnections;
            }
        }
    }
}
