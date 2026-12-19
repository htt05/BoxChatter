namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Schedules and cancels server-side timers for voice call ringing, reconnect grace, and safety caps.
    /// </summary>
    public interface ICallTimeoutScheduler
    {
        /// <summary>
        /// Schedules a ringing timeout after which an unanswered call becomes <c>Missed</c>.
        /// </summary>
        void ScheduleRingingTimeout(Guid callId, TimeSpan delay);

        /// <summary>
        /// Schedules a grace timer after a participant disconnects from an active call.
        /// </summary>
        void ScheduleDisconnectGraceTimeout(Guid callId, Guid disconnectedUserId, TimeSpan delay);

        /// <summary>
        /// Cancels any pending disconnect grace timer for the specified call and user.
        /// </summary>
        void CancelDisconnectGraceTimeout(Guid callId, Guid userId);

        /// <summary>
        /// Schedules the maximum duration safety cap for an active call.
        /// </summary>
        void ScheduleMaxDurationTimeout(Guid callId, TimeSpan delay);

        /// <summary>
        /// Cancels all timers associated with the specified call.
        /// </summary>
        void CancelAllTimers(Guid callId);
    }
}
