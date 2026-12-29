using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Application.Services;
using Microsoft.Extensions.Options;

namespace BoxChatter.API.BackgroundServices
{
    /// <summary>
    /// Periodically purges expired/revoked refresh tokens, old read notifications, and expired RSS posts
    /// to keep free-tier database and media storage within limits.
    /// </summary>
    public sealed class RefreshTokenCleanupService : BackgroundService
    {
        private static readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(24);
        private static readonly TimeSpan _tokenRetentionPeriod = TimeSpan.FromDays(7);
        private static readonly TimeSpan _readNotificationRetentionPeriod = TimeSpan.FromDays(60);
        private const int RssPruneBatchSize = 50;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RefreshTokenCleanupService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="RefreshTokenCleanupService"/> class.
        /// </summary>
        /// <param name="scopeFactory">The service scope factory for resolving scoped repositories.</param>
        /// <param name="logger">The logger instance.</param>
        public RefreshTokenCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<RefreshTokenCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        /// <inheritdoc />
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await RunCleanupAsync(stoppingToken);

            using var timer = new PeriodicTimer(_cleanupInterval);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunCleanupAsync(stoppingToken);
            }
        }

        private async Task RunCleanupAsync(CancellationToken cancellationToken)
        {
            await PurgeOldTokensAsync(cancellationToken);
            await PurgeOldReadNotificationsAsync(cancellationToken);
            await PurgeExpiredRssPostsAsync(cancellationToken);
        }

        private async Task PurgeOldTokensAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var refreshTokenRepository = scope.ServiceProvider.GetRequiredService<IRefreshTokenRepository>();
                var cutoffUtc = DateTime.UtcNow.Subtract(_tokenRetentionPeriod);

                var deletedCount = await refreshTokenRepository.DeleteExpiredOrOldRevokedTokensAsync(
                    cutoffUtc,
                    cancellationToken);

                if (deletedCount > 0)
                {
                    _logger.LogInformation(
                        "Purged {DeletedCount} expired or old revoked refresh tokens before {CutoffUtc:O}.",
                        deletedCount,
                        cutoffUtc);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Graceful shutdown requested.
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while purging expired refresh tokens.");
            }
        }

        private async Task PurgeOldReadNotificationsAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var notificationRepository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
                var cutoffUtc = DateTime.UtcNow.Subtract(_readNotificationRetentionPeriod);

                var deletedCount = await notificationRepository.DeleteOldReadNotificationsAsync(
                    cutoffUtc,
                    cancellationToken);

                if (deletedCount > 0)
                {
                    _logger.LogInformation(
                        "Purged {DeletedCount} read notifications older than {CutoffUtc:O}.",
                        deletedCount,
                        cutoffUtc);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Graceful shutdown requested.
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while purging old read notifications.");
            }
        }

        private async Task PurgeExpiredRssPostsAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var rssSettings = scope.ServiceProvider.GetRequiredService<IOptions<RssSyncSettings>>().Value;
                if (rssSettings.RetentionDays <= 0)
                {
                    return;
                }

                var postRepository = scope.ServiceProvider.GetRequiredService<IPostRepository>();
                var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var fileStorage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
                var cutoffUtc = DateTime.UtcNow.AddDays(-rssSettings.RetentionDays);
                var totalDeleted = 0;

                while (!cancellationToken.IsCancellationRequested)
                {
                    var expiredBatch = await postRepository.GetExpiredExternalPostsAsync(
                        RssFeedSyncService.RssSourceName,
                        cutoffUtc,
                        RssPruneBatchSize,
                        cancellationToken);

                    if (expiredBatch.Count == 0)
                    {
                        break;
                    }

                    var publicIdsToDelete = expiredBatch
                        .SelectMany(p => p.MediaItems)
                        .Select(m => m.PublicId)
                        .Where(id => !string.IsNullOrWhiteSpace(id))
                        .Distinct(StringComparer.Ordinal)
                        .ToList();

                    postRepository.RemovePostsHard(expiredBatch);
                    await unitOfWork.SaveChangesAsync(cancellationToken);

                    foreach (var publicId in publicIdsToDelete)
                    {
                        try
                        {
                            await fileStorage.DeleteAsync(publicId!, cancellationToken);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to delete pruned RSS thumbnail {PublicId}.", publicId);
                        }
                    }

                    totalDeleted += expiredBatch.Count;
                    if (expiredBatch.Count < RssPruneBatchSize)
                    {
                        break;
                    }
                }

                if (totalDeleted > 0)
                {
                    _logger.LogInformation(
                        "Purged {DeletedCount} expired RSS posts older than {RetentionDays} days.",
                        totalDeleted,
                        rssSettings.RetentionDays);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Graceful shutdown requested.
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while purging expired RSS posts.");
            }
        }
    }
}
