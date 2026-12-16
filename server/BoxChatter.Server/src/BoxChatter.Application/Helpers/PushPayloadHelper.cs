using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Helpers
{
    /// <summary>
    /// Helper utilities for Web Push endpoint hashing and payload formatting within gateway limits.
    /// </summary>
    public static partial class PushPayloadHelper
    {
        /// <summary>
        /// Maximum character length for notification preview body to stay well below the 4KB Web Push RFC 8291 limit.
        /// </summary>
        public const int MaxBodyLength = 160;

        /// <summary>
        /// Computes the lowercase SHA-256 hex digest of a push subscription endpoint URL.
        /// </summary>
        /// <param name="endpoint">The raw push endpoint URL.</param>
        /// <returns>A 64-character lowercase hexadecimal digest.</returns>
        public static string ComputeEndpointHash(string endpoint)
        {
            var normalized = endpoint.Trim();
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }

        /// <summary>
        /// Formats a concise, gateway-safe preview string for a chat message.
        /// </summary>
        /// <param name="messageType">The type of chat message.</param>
        /// <param name="content">The raw text content, if any.</param>
        /// <returns>A truncated, single-line notification body.</returns>
        public static string FormatMessagePreview(MessageType messageType, string? content)
        {
            if (messageType == MessageType.Image)
            {
                return string.IsNullOrWhiteSpace(content)
                    ? "[Hình ảnh]"
                    : TruncateText(content, MaxBodyLength);
            }

            if (messageType == MessageType.File)
            {
                return string.IsNullOrWhiteSpace(content)
                    ? "[Tệp đính kèm]"
                    : TruncateText($"📎 {content}", MaxBodyLength);
            }

            return string.IsNullOrWhiteSpace(content)
                ? "Tin nhắn mới"
                : TruncateText(content, MaxBodyLength);
        }

        /// <summary>
        /// Returns <paramref name="iconUrl"/> only if it is an absolute HTTPS URL safe for Service Workers; otherwise <c>null</c>.
        /// </summary>
        /// <param name="iconUrl">Candidate avatar or icon URL.</param>
        /// <returns>An absolute HTTPS URL or <c>null</c>.</returns>
        public static string? ResolveSafeHttpsIconUrl(string? iconUrl)
        {
            if (string.IsNullOrWhiteSpace(iconUrl))
            {
                return null;
            }

            return Uri.TryCreate(iconUrl.Trim(), UriKind.Absolute, out var uri)
                && uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                ? uri.ToString()
                : null;
        }

        /// <summary>
        /// Normalizes whitespace and truncates text to <paramref name="maxLength"/> characters.
        /// </summary>
        /// <param name="value">Input text.</param>
        /// <param name="maxLength">Maximum character length including ellipsis.</param>
        /// <returns>Truncated single-line text.</returns>
        public static string TruncateText(string value, int maxLength = MaxBodyLength)
        {
            var collapsed = WhitespaceRegex().Replace(value.Trim(), " ");
            if (collapsed.Length <= maxLength)
            {
                return collapsed;
            }

            return maxLength <= 3
                ? collapsed[..maxLength]
                : $"{collapsed[..(maxLength - 1)].TrimEnd()}…";
        }

        [GeneratedRegex(@"\s+")]
        private static partial Regex WhitespaceRegex();
    }
}
