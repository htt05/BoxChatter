using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Dispatches queued Web Push notifications to registered user endpoints and cleans up stale subscriptions.
    /// </summary>
    public sealed class WebPushDispatcher : IWebPushDispatcher
    {
        private const int DefaultTimeToLiveSeconds = 86_400;
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly IUserPushSubscriptionRepository _subscriptionRepository;
        private readonly IPushTransportClient _transportClient;
        private readonly WebPushSettings _settings;
        private readonly ILogger<WebPushDispatcher> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="WebPushDispatcher"/> class.
        /// </summary>
        /// <param name="subscriptionRepository">The push subscription repository.</param>
        /// <param name="transportClient">The Web Push HTTP transport client.</param>
        /// <param name="settings">The Web Push configuration settings.</param>
        /// <param name="logger">The logger instance.</param>
        public WebPushDispatcher(
            IUserPushSubscriptionRepository subscriptionRepository,
            IPushTransportClient transportClient,
            IOptions<WebPushSettings> settings,
            ILogger<WebPushDispatcher> logger)
        {
            _subscriptionRepository = subscriptionRepository;
            _transportClient = transportClient;
            _settings = settings.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task DispatchAsync(PushDispatchWorkItem workItem, CancellationToken cancellationToken = default)
        {
            if (!_settings.IsConfigured || workItem.RecipientUserIds.Count == 0)
            {
                return;
            }

            var recipientIds = workItem.RecipientUserIds.Distinct().ToList();
            var subscriptions = await _subscriptionRepository.GetByUserIdsAsync(recipientIds, cancellationToken);
            if (subscriptions.Count == 0)
            {
                return;
            }

            var safeIcon = PushPayloadHelper.ResolveSafeHttpsIconUrl(workItem.IconUrl)
                ?? "/web-app-manifest-192x192.png";
            var conversationIdStr = workItem.ConversationId.ToString("D");
            var payloadType = string.IsNullOrWhiteSpace(workItem.PayloadType) ? "message" : workItem.PayloadType;
            var resolvedTag = string.IsNullOrWhiteSpace(workItem.Tag)
                ? $"boxchatter-conv-{conversationIdStr}"
                : workItem.Tag;
            var resolvedUrl = string.IsNullOrWhiteSpace(workItem.TargetUrl)
                ? $"/messages?conv={conversationIdStr}"
                : workItem.TargetUrl;
            var ttlSeconds = workItem.TimeToLiveSeconds.HasValue
                ? Math.Clamp(workItem.TimeToLiveSeconds.Value, 1, DefaultTimeToLiveSeconds)
                : DefaultTimeToLiveSeconds;

            var payloadJson = JsonSerializer.Serialize(new
            {
                type = payloadType == "message" ? null : payloadType,
                title = PushPayloadHelper.TruncateText(workItem.Title, 80),
                body = PushPayloadHelper.TruncateText(workItem.Body, PushPayloadHelper.MaxBodyLength),
                icon = safeIcon,
                tag = resolvedTag,
                conversationId = conversationIdStr,
                url = resolvedUrl,
                callId = workItem.CallId?.ToString("D"),
                requireInteraction = workItem.RequireInteraction ? (bool?)true : null,
                rejectUrl = string.IsNullOrWhiteSpace(workItem.RejectUrl) ? null : workItem.RejectUrl,
                rejectToken = string.IsNullOrWhiteSpace(workItem.RejectToken) ? null : workItem.RejectToken,
                actions = workItem.Actions is { Count: > 0 } ? workItem.Actions : null
            }, _jsonOptions);

            VapidAuthentication vapidAuth;
            try
            {
                vapidAuth = new VapidAuthentication(_settings.PublicKey.Trim(), _settings.PrivateKey.Trim())
                {
                    Subject = _settings.Subject.Trim()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Invalid VAPID credentials configured in WebPushSettings.");
                return;
            }

            using (vapidAuth)
            {
                var expiredHashes = new List<string>();
                var deliveredIds = new List<Guid>();

                foreach (var sub in subscriptions)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        break;
                    }

                    var pushSubscription = new PushSubscription
                    {
                        Endpoint = sub.Endpoint
                    };
                    pushSubscription.SetKey(PushEncryptionKeyName.P256DH, sub.P256dh);
                    pushSubscription.SetKey(PushEncryptionKeyName.Auth, sub.Auth);

                    var pushMessage = new PushMessage(payloadJson)
                    {
                        TimeToLive = ttlSeconds,
                        Urgency = PushMessageUrgency.High
                    };

                    try
                    {
                        await _transportClient.SendAsync(pushSubscription, pushMessage, vapidAuth, cancellationToken);
                        deliveredIds.Add(sub.Id);
                    }
                    catch (PushServiceClientException ex)
                        when (ex.StatusCode == HttpStatusCode.NotFound || ex.StatusCode == HttpStatusCode.Gone)
                    {
                        expiredHashes.Add(sub.EndpointHash);
                        _logger.LogInformation(
                            "Removing expired Web Push subscription {SubscriptionId} (HTTP {StatusCode}).",
                            sub.Id,
                            (int)ex.StatusCode);
                    }
                    catch (PushServiceClientException ex)
                    {
                        var host = Uri.TryCreate(sub.Endpoint, UriKind.Absolute, out var uri) ? uri.Host : "unknown";
                        _logger.LogWarning(
                            ex,
                            "Web Push gateway returned HTTP {StatusCode} for host {PushHost}.",
                            (int)ex.StatusCode,
                            host);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        var host = Uri.TryCreate(sub.Endpoint, UriKind.Absolute, out var uri) ? uri.Host : "unknown";
                        _logger.LogWarning(ex, "Failed to dispatch Web Push notification to host {PushHost}.", host);
                    }
                }

                if (expiredHashes.Count > 0)
                {
                    await _subscriptionRepository.RemoveByEndpointHashesAsync(expiredHashes, cancellationToken);
                }

                if (deliveredIds.Count > 0)
                {
                    await _subscriptionRepository.TouchLastUsedAtAsync(deliveredIds, DateTime.UtcNow, cancellationToken);
                }
            }
        }
    }
}
