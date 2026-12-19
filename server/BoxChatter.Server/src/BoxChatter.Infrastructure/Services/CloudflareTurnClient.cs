using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Models.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Cloudflare Realtime TURN client calling <c>POST /v1/turn/keys/{keyId}/credentials/generate-ice-servers</c>.
    /// </summary>
    public sealed class CloudflareTurnClient : ICloudflareTurnClient
    {
        private readonly HttpClient _httpClient;
        private readonly CallSettings _callSettings;
        private readonly ILogger<CloudflareTurnClient> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="CloudflareTurnClient"/> class.
        /// </summary>
        public CloudflareTurnClient(
            HttpClient httpClient,
            IOptions<CallSettings> callSettings,
            ILogger<CloudflareTurnClient> logger)
        {
            _httpClient = httpClient;
            _callSettings = callSettings.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_callSettings.CloudflareTurnKeyId)
            && !string.IsNullOrWhiteSpace(_callSettings.CloudflareTurnApiToken);

        /// <inheritdoc />
        public async Task<IceServersResponse?> GenerateIceServersAsync(
            Guid userId,
            int ttlSeconds,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured)
            {
                return null;
            }

            var safeTtl = Math.Clamp(ttlSeconds, 60, 172_800);
            var keyId = Uri.EscapeDataString(_callSettings.CloudflareTurnKeyId.Trim());
            var endpoint = $"https://rtc.live.cloudflare.com/v1/turn/keys/{keyId}/credentials/generate-ice-servers";

            var payload = JsonSerializer.Serialize(new
            {
                ttl = safeTtl,
                customIdentifier = userId.ToString("N")
            });

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                _callSettings.CloudflareTurnApiToken.Trim());

            try
            {
                using var response = await _httpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Cloudflare TURN credential request returned HTTP {StatusCode}. Falling back to configured STUN/TURN.",
                        (int)response.StatusCode);
                    return null;
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

                if (!doc.RootElement.TryGetProperty("iceServers", out var serversElement)
                    || serversElement.ValueKind != JsonValueKind.Array)
                {
                    _logger.LogWarning("Cloudflare TURN response did not contain an iceServers array.");
                    return null;
                }

                var items = new List<IceServerItemResponse>();
                foreach (var entry in serversElement.EnumerateArray())
                {
                    var urls = ReadUrls(entry);
                    if (urls.Count == 0)
                    {
                        continue;
                    }

                    items.Add(new IceServerItemResponse
                    {
                        Urls = urls,
                        Username = ReadOptionalString(entry, "username"),
                        Credential = ReadOptionalString(entry, "credential")
                    });
                }

                if (items.Count == 0)
                {
                    _logger.LogWarning("Cloudflare TURN response returned zero usable ICE servers.");
                    return null;
                }

                return new IceServersResponse
                {
                    IceServers = items,
                    TtlSeconds = safeTtl
                };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to fetch Cloudflare TURN ICE servers. Falling back to configured STUN/TURN.");
                return null;
            }
        }

        private static List<string> ReadUrls(JsonElement entry)
        {
            var result = new List<string>();
            if (!entry.TryGetProperty("urls", out var urlsElement))
            {
                return result;
            }

            if (urlsElement.ValueKind == JsonValueKind.String)
            {
                var value = urlsElement.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    result.Add(value.Trim());
                }
            }
            else if (urlsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var url in urlsElement.EnumerateArray())
                {
                    if (url.ValueKind == JsonValueKind.String)
                    {
                        var value = url.GetString();
                        if (!string.IsNullOrWhiteSpace(value))
                        {
                            result.Add(value.Trim());
                        }
                    }
                }
            }

            return result;
        }

        private static string? ReadOptionalString(JsonElement entry, string propertyName)
        {
            if (entry.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString();
            }

            return null;
        }
    }
}
