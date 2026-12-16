using BoxChatter.Application.Interfaces;
using BoxChatter.Infrastructure.Services;

namespace BoxChatter.API.BackgroundServices
{
    /// <summary>
    /// Background hosted worker that drains queued Web Push notifications and dispatches them in isolated DI scopes.
    /// </summary>
    public sealed class WebPushBackgroundService : BackgroundService
    {
        private static readonly TimeSpan _dispatchTimeout = TimeSpan.FromSeconds(20);

        private readonly WebPushService _queueService;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<WebPushBackgroundService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="WebPushBackgroundService"/> class.
        /// </summary>
        /// <param name="queueService">The singleton Web Push channel queue.</param>
        /// <param name="scopeFactory">The DI scope factory for resolving scoped repositories and dispatchers.</param>
        /// <param name="logger">The logger instance.</param>
        public WebPushBackgroundService(
            WebPushService queueService,
            IServiceScopeFactory scopeFactory,
            ILogger<WebPushBackgroundService> logger)
        {
            _queueService = queueService;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        /// <inheritdoc />
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var workItem in _queueService.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var dispatcher = scope.ServiceProvider.GetRequiredService<IWebPushDispatcher>();

                    using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                    timeoutCts.CancelAfter(_dispatchTimeout);

                    await dispatcher.DispatchAsync(workItem, timeoutCts.Token);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Unhandled error dispatching Web Push for conversation {ConversationId}.",
                        workItem.ConversationId);
                }
            }
        }
    }
}
