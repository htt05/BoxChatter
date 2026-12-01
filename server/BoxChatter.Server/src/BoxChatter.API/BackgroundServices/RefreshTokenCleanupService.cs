using BoxChatter.Application.Interfaces;

namespace BoxChatter.API.BackgroundServices
{
    /// <summary>
    /// Periodically purges expired and old revoked refresh tokens to prevent table bloat.
    /// </summary>
    public sealed class RefreshTokenCleanupService : BackgroundService
    {
        private static readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(24);
        private static readonly TimeSpan _retentionPeriod = TimeSpan.FromDays(7);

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
            await PurgeOldTokensAsync(stoppingToken);

            using var timer = new PeriodicTimer(_cleanupInterval);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await PurgeOldTokensAsync(stoppingToken);
            }
        }

        private async Task PurgeOldTokensAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var refreshTokenRepository = scope.ServiceProvider.GetRequiredService<IRefreshTokenRepository>();
                var cutoffUtc = DateTime.UtcNow.Subtract(_retentionPeriod);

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
    }
}
