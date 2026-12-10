using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Streams responses from Google Gemini API (<c>gemini-2.5-flash</c>) via Server-Sent Events,
    /// with optional fallback to an OpenAI-compatible provider (e.g., Groq) when configured.
    /// </summary>
    public sealed class GeminiAiChatService : IAiChatService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly AiSettings _settings;
        private readonly ILogger<GeminiAiChatService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="GeminiAiChatService"/> class.
        /// </summary>
        /// <param name="httpClientFactory">The HTTP client factory.</param>
        /// <param name="settings">The AI configuration settings.</param>
        /// <param name="logger">The logger instance.</param>
        public GeminiAiChatService(
            IHttpClientFactory httpClientFactory,
            IOptions<AiSettings> settings,
            ILogger<GeminiAiChatService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        public async IAsyncEnumerable<string> StreamReplyAsync(
            string systemPrompt,
            IReadOnlyList<AiChatTurn> history,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (!_settings.IsConfigured)
            {
                throw new InvalidOperationException("Gemini AI API key is not configured.");
            }

            var timeoutSeconds = Math.Max(5, _settings.TimeoutSeconds);
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            Exception? primaryException = null;
            var primaryStream = StreamGeminiAsync(systemPrompt, history, timeoutCts.Token);
            await using var enumerator = primaryStream.GetAsyncEnumerator(timeoutCts.Token);

            while (true)
            {
                bool hasNext;
                try
                {
                    hasNext = await enumerator.MoveNextAsync();
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && _settings.IsFallbackConfigured && !cancellationToken.IsCancellationRequested)
                {
                    primaryException = ex;
                    break;
                }

                if (!hasNext)
                {
                    yield break;
                }

                yield return enumerator.Current;
            }

            if (primaryException is not null && _settings.IsFallbackConfigured)
            {
                _logger.LogWarning(
                    primaryException,
                    "Primary Gemini AI provider failed. Switching to fallback provider {FallbackProvider}.",
                    _settings.FallbackProvider);

                await foreach (var chunk in StreamOpenAiCompatibleFallbackAsync(systemPrompt, history, timeoutCts.Token))
                {
                    yield return chunk;
                }
            }
        }

        private async IAsyncEnumerable<string> StreamGeminiAsync(
            string systemPrompt,
            IReadOnlyList<AiChatTurn> history,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient();
            var baseUrl = _settings.BaseUrl.TrimEnd('/');
            var endpoint = $"{baseUrl}/v1beta/models/{Uri.EscapeDataString(_settings.Model)}:streamGenerateContent?alt=sse";

            var payload = new
            {
                systemInstruction = new
                {
                    parts = new[] { new { text = systemPrompt } }
                },
                contents = history.Select(turn => new
                {
                    role = turn.Role == "model" ? "model" : "user",
                    parts = new[] { new { text = turn.Content } }
                })
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Add("x-goog-api-key", _settings.ApiKey);
            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using var response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new HttpRequestException("Gemini API quota exceeded (429).", null, response.StatusCode);
            }

            response.EnsureSuccessStatusCode();

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(responseStream, Encoding.UTF8);

            while (!reader.EndOfStream)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var line = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.Ordinal))
                {
                    continue;
                }

                var jsonPayload = line["data:".Length..].Trim();
                if (string.IsNullOrEmpty(jsonPayload) || jsonPayload == "[DONE]")
                {
                    continue;
                }

                var chunkText = ExtractGeminiText(jsonPayload);
                if (!string.IsNullOrEmpty(chunkText))
                {
                    yield return chunkText;
                }
            }
        }

        private async IAsyncEnumerable<string> StreamOpenAiCompatibleFallbackAsync(
            string systemPrompt,
            IReadOnlyList<AiChatTurn> history,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient();
            var baseUrl = _settings.FallbackBaseUrl.TrimEnd('/');
            var endpoint = $"{baseUrl}/chat/completions";

            var messages = new List<object>
            {
                new { role = "system", content = systemPrompt }
            };

            foreach (var turn in history)
            {
                messages.Add(new
                {
                    role = turn.Role == "model" ? "assistant" : "user",
                    content = turn.Content
                });
            }

            var payload = new
            {
                model = _settings.FallbackModel,
                stream = true,
                messages
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Add("Authorization", $"Bearer {_settings.FallbackApiKey}");
            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using var response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(responseStream, Encoding.UTF8);

            while (!reader.EndOfStream)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var line = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.Ordinal))
                {
                    continue;
                }

                var jsonPayload = line["data:".Length..].Trim();
                if (string.IsNullOrEmpty(jsonPayload) || jsonPayload == "[DONE]")
                {
                    break;
                }

                var chunkText = ExtractOpenAiText(jsonPayload);
                if (!string.IsNullOrEmpty(chunkText))
                {
                    yield return chunkText;
                }
            }
        }

        private static string? ExtractGeminiText(string jsonPayload)
        {
            using var doc = JsonDocument.Parse(jsonPayload);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                return null;
            }

            var firstCandidate = candidates[0];
            if (!firstCandidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var textElement) &&
                    textElement.ValueKind == JsonValueKind.String)
                {
                    sb.Append(textElement.GetString());
                }
            }

            return sb.Length > 0 ? sb.ToString() : null;
        }

        private static string? ExtractOpenAiText(string jsonPayload)
        {
            using var doc = JsonDocument.Parse(jsonPayload);
            if (!doc.RootElement.TryGetProperty("choices", out var choices) ||
                choices.ValueKind != JsonValueKind.Array ||
                choices.GetArrayLength() == 0)
            {
                return null;
            }

            var firstChoice = choices[0];
            if (!firstChoice.TryGetProperty("delta", out var delta) ||
                !delta.TryGetProperty("content", out var contentElement) ||
                contentElement.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            return contentElement.GetString();
        }
    }
}
