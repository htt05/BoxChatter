namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Enforces per-user rate limits for AI chatbot requests to protect free-tier API quotas.
    /// </summary>
    public interface IAiRateLimitService
    {
        /// <summary>
        /// Attempts to consume one AI request quota slot for the specified user.
        /// </summary>
        /// <param name="userId">The requesting user's identifier.</param>
        /// <returns><c>true</c> if the request is allowed; otherwise, <c>false</c>.</returns>
        bool TryConsumeQuota(Guid userId);
    }
}
