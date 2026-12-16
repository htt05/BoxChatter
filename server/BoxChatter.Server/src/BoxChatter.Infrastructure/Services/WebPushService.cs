using System.Threading.Channels;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using Microsoft.Extensions.Options;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Singleton in-memory channel queue for scheduling non-blocking Web Push notifications.
    /// </summary>
    public sealed class WebPushService : IWebPushService
    {
        private readonly Channel<PushDispatchWorkItem> _channel;
        private readonly IOptionsMonitor<WebPushSettings> _settingsMonitor;

        /// <summary>
        /// Initializes a new instance of the <see cref="WebPushService"/> class.
        /// </summary>
        /// <param name="settingsMonitor">The Web Push configuration monitor.</param>
        public WebPushService(IOptionsMonitor<WebPushSettings> settingsMonitor)
        {
            _settingsMonitor = settingsMonitor;
            _channel = Channel.CreateBounded<PushDispatchWorkItem>(new BoundedChannelOptions(1000)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false
            });
        }

        /// <summary>
        /// Reads queued Web Push work items asynchronously until shutdown.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for shutdown requests.</param>
        /// <returns>An asynchronous stream of queued push dispatch items.</returns>
        public IAsyncEnumerable<PushDispatchWorkItem> ReadAllAsync(CancellationToken cancellationToken)
        {
            return _channel.Reader.ReadAllAsync(cancellationToken);
        }

        /// <inheritdoc />
        public void EnqueueMessagePush(PushDispatchWorkItem workItem)
        {
            if (!_settingsMonitor.CurrentValue.IsConfigured || workItem.RecipientUserIds.Count == 0)
            {
                return;
            }

            _channel.Writer.TryWrite(workItem);
        }
    }
}
