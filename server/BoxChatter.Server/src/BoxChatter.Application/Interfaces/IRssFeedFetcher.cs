namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Represents a parsed item from an external RSS or Atom feed.
    /// </summary>
    public sealed record RssParsedItem(
        string ExternalId,
        string Title,
        string? SummaryText,
        string? LinkUrl,
        string? ThumbnailUrl,
        DateTime PublishedAtUtc);

    /// <summary>
    /// Represents downloaded image binary content with its inferred file name.
    /// </summary>
    public sealed record DownloadedImagePayload(
        byte[] Bytes,
        string FileName);

    /// <summary>
    /// Fetches and parses RSS/Atom feeds and downloads validated thumbnail images.
    /// </summary>
    public interface IRssFeedFetcher
    {
        /// <summary>
        /// Fetches and safely parses items from the specified RSS/Atom feed URL.
        /// </summary>
        /// <param name="feedUrl">The feed URL to fetch.</param>
        /// <param name="maxItems">The maximum number of items to return.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of parsed feed items.</returns>
        Task<IReadOnlyList<RssParsedItem>> FetchFeedAsync(
            string feedUrl,
            int maxItems,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Downloads a thumbnail image from an external HTTP/HTTPS URL if it is safe and within size limits.
        /// </summary>
        /// <param name="imageUrl">The image URL to download.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The downloaded payload, or <c>null</c> if the image could not be safely fetched.</returns>
        Task<DownloadedImagePayload?> DownloadThumbnailAsync(
            string imageUrl,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Fetches the target article web page and extracts readable plain-text paragraphs.
        /// </summary>
        /// <param name="articleUrl">The canonical article URL.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>Extracted article body text, or <c>null</c> if unavailable.</returns>
        Task<string?> FetchArticleContentAsync(
            string articleUrl,
            CancellationToken cancellationToken = default);
    }
}
