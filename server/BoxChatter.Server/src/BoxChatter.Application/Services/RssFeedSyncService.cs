using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BoxChatter.Application.Services
{
    /// <summary>
    /// Synchronizes configured RSS/Atom feeds into public BoxChatter News Feed posts.
    /// </summary>
    public class RssFeedSyncService : IRssFeedSyncService
    {
        /// <summary>
        /// The external source identifier stored on RSS-imported posts.
        /// </summary>
        public const string RssSourceName = "Rss";

        private readonly IRssFeedFetcher _feedFetcher;
        private readonly IPostRepository _postRepository;
        private readonly IUserRepository _userRepository;
        private readonly IFileStorageService _fileStorageService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly RssSyncSettings _settings;
        private readonly ILogger<RssFeedSyncService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="RssFeedSyncService"/> class.
        /// </summary>
        public RssFeedSyncService(
            IRssFeedFetcher feedFetcher,
            IPostRepository postRepository,
            IUserRepository userRepository,
            IFileStorageService fileStorageService,
            IUnitOfWork unitOfWork,
            IOptions<RssSyncSettings> settings,
            ILogger<RssFeedSyncService> logger)
        {
            _feedFetcher = feedFetcher;
            _postRepository = postRepository;
            _userRepository = userRepository;
            _fileStorageService = fileStorageService;
            _unitOfWork = unitOfWork;
            _settings = settings.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<int> SyncAllFeedsAsync(CancellationToken cancellationToken = default)
        {
            if (!_settings.Enabled || _settings.Feeds.Count == 0)
            {
                return 0;
            }

            var author = await _userRepository.GetByIdAsync(_settings.DefaultAuthorUserId, cancellationToken);
            if (author is null)
            {
                _logger.LogWarning(
                    "RSS sync skipped because DefaultAuthorUserId {AuthorUserId} does not exist in Users table.",
                    _settings.DefaultAuthorUserId);
                return 0;
            }

            var totalImported = 0;
            var maxItems = Math.Clamp(_settings.MaxItemsPerFeedPerRun, 1, 50);

            foreach (var feed in _settings.Feeds.Where(f => f.Enabled && !string.IsNullOrWhiteSpace(f.FeedUrl)))
            {
                try
                {
                    var imported = await SyncSingleFeedAsync(feed, author.Id, maxItems, cancellationToken);
                    totalImported += imported;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Failed to synchronize RSS feed '{FeedName}' ({FeedUrl}).",
                        feed.Name,
                        feed.FeedUrl);
                }
            }

            return totalImported;
        }

        private async Task<int> SyncSingleFeedAsync(
            RssFeedSourceOptions feed,
            Guid authorUserId,
            int maxItems,
            CancellationToken cancellationToken)
        {
            var items = await _feedFetcher.FetchFeedAsync(feed.FeedUrl, maxItems, cancellationToken);
            if (items.Count == 0)
            {
                return 0;
            }

            var normalizedItems = items
                .Where(item => !string.IsNullOrWhiteSpace(item.ExternalId))
                .Select(item => (Item: item, NormalizedId: RssContentSanitizer.NormalizeExternalId(item.ExternalId)))
                .DistinctBy(x => x.NormalizedId, StringComparer.Ordinal)
                .ToList();

            if (normalizedItems.Count == 0)
            {
                return 0;
            }

            var existingIds = await _postRepository.GetExistingExternalPostIdsAsync(
                RssSourceName,
                normalizedItems.Select(x => x.NormalizedId),
                cancellationToken);

            var utcNow = DateTime.UtcNow;
            var sourceDisplayName = string.IsNullOrWhiteSpace(feed.Name)
                ? null
                : feed.Name.Trim()[..Math.Min(feed.Name.Trim().Length, 100)];

            var postsToInsert = new List<Post>();

            foreach (var (item, normalizedId) in normalizedItems)
            {
                if (existingIds.Contains(normalizedId))
                {
                    continue;
                }

                var cleanSummary = RssContentSanitizer.StripHtmlAndNormalize(item.SummaryText);
                string? fullArticleText = null;
                if (_settings.FetchFullArticle
                    && cleanSummary.Length < 800
                    && !string.IsNullOrWhiteSpace(item.LinkUrl))
                {
                    fullArticleText = await _feedFetcher.FetchArticleContentAsync(item.LinkUrl, cancellationToken);
                }

                var content = RssContentSanitizer.BuildPostContent(item.Title, item.SummaryText, fullArticleText);
                if (string.IsNullOrWhiteSpace(content))
                {
                    continue;
                }

                var post = new Post
                {
                    Id = UuidGenerator.NewUuidV7(),
                    UserId = authorUserId,
                    Content = content,
                    Privacy = PostPrivacy.Public,
                    ExternalSource = RssSourceName,
                    ExternalSourceName = sourceDisplayName,
                    ExternalPostId = normalizedId,
                    ExternalUrl = RssContentSanitizer.NormalizeHttpUrl(item.LinkUrl),
                    CreatedAt = RssContentSanitizer.ClampPublishedAt(item.PublishedAtUtc, utcNow)
                };

                if (!string.IsNullOrWhiteSpace(item.ThumbnailUrl))
                {
                    if (_settings.DownloadThumbnails)
                    {
                        var media = await TryImportThumbnailAsync(item.ThumbnailUrl, authorUserId, cancellationToken);
                        if (media is not null)
                        {
                            media.PostId = post.Id;
                            post.MediaItems.Add(media);
                        }
                    }
                    else
                    {
                        var externalImageUrl = RssContentSanitizer.NormalizeHttpUrl(item.ThumbnailUrl);
                        if (!string.IsNullOrWhiteSpace(externalImageUrl))
                        {
                            post.MediaItems.Add(new PostMedia
                            {
                                Id = UuidGenerator.NewUuidV7(),
                                PostId = post.Id,
                                Url = externalImageUrl,
                                PublicId = null,
                                MediaType = MediaType.Image,
                                SortOrder = 0
                            });
                        }
                    }
                }

                postsToInsert.Add(post);
            }

            if (postsToInsert.Count == 0)
            {
                return 0;
            }

            foreach (var post in postsToInsert)
            {
                await _postRepository.AddAsync(post, cancellationToken);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Synchronized {Count} new posts from RSS feed '{FeedName}'.",
                postsToInsert.Count,
                feed.Name);

            return postsToInsert.Count;
        }

        private async Task<PostMedia?> TryImportThumbnailAsync(
            string thumbnailUrl,
            Guid authorUserId,
            CancellationToken cancellationToken)
        {
            try
            {
                var payload = await _feedFetcher.DownloadThumbnailAsync(thumbnailUrl, cancellationToken);
                if (payload is null || payload.Bytes.Length == 0)
                {
                    return null;
                }

                using var stream = new MemoryStream(payload.Bytes, writable: false);
                var validated = MediaUploadValidator.ValidateAndResolve(
                    stream,
                    payload.FileName,
                    payload.Bytes.Length,
                    "post");

                if (!validated.IsImage)
                {
                    return null;
                }

                stream.Position = 0;
                var scopedFolder = $"{validated.Folder}/{authorUserId:N}";
                var uploadResult = await _fileStorageService.UploadImageAsync(
                    stream,
                    payload.FileName,
                    scopedFolder,
                    cancellationToken);

                return new PostMedia
                {
                    Id = UuidGenerator.NewUuidV7(),
                    Url = uploadResult.Url,
                    PublicId = uploadResult.PublicId,
                    MediaType = MediaType.Image,
                    Width = uploadResult.Width,
                    Height = uploadResult.Height,
                    SortOrder = 0
                };
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogDebug(ex, "Skipping invalid or unreachable RSS thumbnail {ThumbnailUrl}.", thumbnailUrl);
                return null;
            }
        }
    }
}
