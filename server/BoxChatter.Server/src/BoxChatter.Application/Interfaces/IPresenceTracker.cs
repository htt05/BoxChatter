namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Tracks active real-time connections per user to support multi-tab online presence.
    /// </summary>
    public interface IPresenceTracker
    {
        /// <summary>
        /// Registers a newly opened connection for the specified user.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="connectionId">The unique SignalR connection identifier.</param>
        /// <returns><c>true</c> if this is the user's first active connection (transitioned offline to online); otherwise, <c>false</c>.</returns>
        bool UserConnected(Guid userId, string connectionId);

        /// <summary>
        /// Unregisters a closed connection for the specified user.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="connectionId">The unique SignalR connection identifier.</param>
        /// <returns><c>true</c> if this was the user's last active connection (transitioned online to offline); otherwise, <c>false</c>.</returns>
        bool UserDisconnected(Guid userId, string connectionId);

        /// <summary>
        /// Filters the provided user identifiers to those currently holding at least one active connection.
        /// </summary>
        /// <param name="userIds">The candidate user identifiers.</param>
        /// <returns>The subset of user identifiers that are currently online.</returns>
        IReadOnlyCollection<Guid> GetOnlineUsers(IEnumerable<Guid> userIds);

        /// <summary>
        /// Determines whether the specified user currently has at least one active connection.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <returns><c>true</c> if the user is online; otherwise, <c>false</c>.</returns>
        bool IsOnline(Guid userId);

        /// <summary>
        /// Removes all tracked connections for the specified user (e.g., during explicit logout).
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <returns><c>true</c> if the user previously had at least one active connection; otherwise, <c>false</c>.</returns>
        bool ClearUserConnections(Guid userId);
    }
}
