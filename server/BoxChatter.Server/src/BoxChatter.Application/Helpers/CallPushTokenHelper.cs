using System.Security.Cryptography;
using System.Text;

namespace BoxChatter.Application.Helpers
{
    /// <summary>
    /// Generates and validates short-lived HMAC tokens for rejecting incoming calls from Web Push actions.
    /// </summary>
    public static class CallPushTokenHelper
    {
        /// <summary>
        /// Generates a URL-safe HMAC-SHA256 reject token bound to a specific call and callee.
        /// </summary>
        public static string GenerateRejectToken(
            Guid callId,
            Guid calleeId,
            DateTime expiresAtUtc,
            string signingSecret)
        {
            var expiresUnix = new DateTimeOffset(DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc)).ToUnixTimeSeconds();
            var payload = $"{callId:D}:{calleeId:D}:{expiresUnix}";
            var signature = ComputeSignature(payload, signingSecret);
            return $"{expiresUnix}.{signature}";
        }

        /// <summary>
        /// Validates a Web Push reject token against the call identifier, callee identifier, and expiration time.
        /// </summary>
        public static bool ValidateRejectToken(
            string? token,
            Guid callId,
            Guid calleeId,
            string signingSecret,
            DateTime nowUtc)
        {
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(signingSecret))
            {
                return false;
            }

            var parts = token.Split('.', 2, StringSplitOptions.None);
            if (parts.Length != 2 || !long.TryParse(parts[0], out var expiresUnix))
            {
                return false;
            }

            var nowUnix = new DateTimeOffset(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc)).ToUnixTimeSeconds();
            if (expiresUnix < nowUnix)
            {
                return false;
            }

            var payload = $"{callId:D}:{calleeId:D}:{expiresUnix}";
            var expectedSig = ComputeSignature(payload, signingSecret);

            var providedBytes = Encoding.UTF8.GetBytes(parts[1]);
            var expectedBytes = Encoding.UTF8.GetBytes(expectedSig);
            return providedBytes.Length == expectedBytes.Length
                && CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
        }

        private static string ComputeSignature(string payload, string signingSecret)
        {
            var keyBytes = Encoding.UTF8.GetBytes(signingSecret);
            var payloadBytes = Encoding.UTF8.GetBytes(payload);
            var hash = HMACSHA256.HashData(keyBytes, payloadBytes);
            return Convert.ToBase64String(hash)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }
    }
}
