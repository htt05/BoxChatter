namespace BoxChatter.Application.Models.Settings
{
    /// <summary>
    /// Configuration settings for periodic RSS/Atom news feed synchronization.
    /// </summary>
    public class RssSyncSettings
    {
        /// <summary>
        /// The configuration section name in <c>appsettings.json</c>.
        /// </summary>
        public const string SectionName = "RssSyncSettings";

        /// <summary>
        /// Gets or sets a value indicating whether RSS feed synchronization is enabled.
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Gets or sets the interval in minutes between sync cycles.
        /// </summary>
        public int SyncIntervalMinutes { get; set; } = 30;

        /// <summary>
        /// Gets or sets the maximum number of items imported per feed in a single sync cycle.
        /// </summary>
        public int MaxItemsPerFeedPerRun { get; set; } = 10;

        /// <summary>
        /// Gets or sets a value indicating whether article thumbnail images should be downloaded and persisted.
        /// Defaults to <c>false</c> to conserve free-tier storage.
        /// </summary>
        public bool DownloadThumbnails { get; set; } = false;

        /// <summary>
        /// Gets or sets how many days synced RSS posts are retained before cleanup (set <c>0</c> to disable pruning).
        /// </summary>
        public int RetentionDays { get; set; } = 30;

        /// <summary>
        /// Gets or sets a value indicating whether to fetch full article text from the source link when the RSS summary is short.
        /// </summary>
        public bool FetchFullArticle { get; set; } = true;

        /// <summary>
        /// Gets or sets the fixed system user identifier used as the author of synced RSS posts.
        /// </summary>
        public Guid DefaultAuthorUserId { get; set; } = Guid.Parse("01900000-0000-7000-8000-000000000002");

        /// <summary>
        /// Gets or sets the list of configured RSS/Atom feed sources.
        /// </summary>
        public List<RssFeedSourceOptions> Feeds { get; set; } = new();
    }

    /// <summary>
    /// Represents a single RSS or Atom feed source configuration.
    /// </summary>
    public class RssFeedSourceOptions
    {
        /// <summary>
        /// Gets or sets the human-readable source name (e.g., <c>"VnExpress Số hóa"</c>).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the HTTPS/HTTP RSS or Atom feed URL.
        /// </summary>
        public string FeedUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether this feed source is active.
        /// </summary>
        public bool Enabled { get; set; } = true;
    }
}
