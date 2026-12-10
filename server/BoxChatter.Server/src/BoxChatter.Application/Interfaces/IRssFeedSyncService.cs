namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Synchronizes configured RSS/Atom feeds into BoxChatter News Feed posts.
    /// </summary>
    public interface IRssFeedSyncService
    {
        /// <summary>
        /// Fetches all enabled RSS feeds and persists new, non-duplicate public posts.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The total number of newly created posts in this sync run.</returns>
        Task<int> SyncAllFeedsAsync(CancellationToken cancellationToken = default);
    }
}
