using System.Net;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Abstraction over <see cref="PushServiceClient"/> to enable unit testing of Web Push delivery.
    /// </summary>
    public interface IPushTransportClient
    {
        /// <summary>
        /// Sends an encrypted Web Push message to a push service endpoint using VAPID authentication.
        /// </summary>
        /// <param name="subscription">Target Web Push subscription.</param>
        /// <param name="message">Push message payload and delivery options.</param>
        /// <param name="authentication">VAPID authentication credentials.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation or timeout.</param>
        Task SendAsync(
            PushSubscription subscription,
            PushMessage message,
            VapidAuthentication authentication,
            CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Production implementation of <see cref="IPushTransportClient"/> backed by <see cref="PushServiceClient"/>.
    /// </summary>
    public sealed class LibNetPushTransportClient : IPushTransportClient
    {
        private readonly PushServiceClient _client;

        /// <summary>
        /// Initializes a new instance of the <see cref="LibNetPushTransportClient"/> class.
        /// </summary>
        /// <param name="client">The configured <see cref="PushServiceClient"/> instance.</param>
        public LibNetPushTransportClient(PushServiceClient client)
        {
            _client = client;
        }

        /// <inheritdoc />
        public Task SendAsync(
            PushSubscription subscription,
            PushMessage message,
            VapidAuthentication authentication,
            CancellationToken cancellationToken = default)
        {
            return _client.RequestPushMessageDeliveryAsync(
                subscription,
                message,
                authentication,
                VapidAuthenticationScheme.Vapid,
                cancellationToken);
        }
    }
}
