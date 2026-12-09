using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using Microsoft.Extensions.Options;

namespace BoxChatter.API.BackgroundServices
{
    /// <summary>
    /// Periodically synchronizes configured external RSS/Atom feeds into public News Feed posts.
    /// </summary>
    public sealed class RssSyncBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly RssSyncSettings _settings;
        private readonly ILogger<RssSyncBackgroundService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="RssSyncBackgroundService"/> class.
        /// </summary>
        public RssSyncBackgroundService(
            IServiceScopeFactory scopeFactory,
            IOptions<RssSyncSettings> settings,
            ILogger<RssSyncBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _settings = settings.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_settings.Enabled)
            {
                _logger.LogInformation("RssSyncBackgroundService is disabled by configuration.");
                return;
            }

            // Delay slightly on startup so Kestrel finishes booting before initial feed fetch
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            await RunSyncCycleAsync(stoppingToken);

            var intervalMinutes = Math.Max(1, _settings.SyncIntervalMinutes);
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(intervalMinutes));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunSyncCycleAsync(stoppingToken);
            }
        }

        private async Task RunSyncCycleAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var syncService = scope.ServiceProvider.GetRequiredService<IRssFeedSyncService>();
                await syncService.SyncAllFeedsAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Graceful shutdown requested.
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during RSS feed synchronization cycle.");
            }
        }
    }
}
