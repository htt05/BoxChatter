using System.Security.Cryptography;

namespace BoxChatter.Application.Helpers
{
    /// <summary>
    /// Provides helper methods for generating time-ordered UUIDv7 identifiers.
    /// </summary>
    public static class UuidGenerator
    {
        /// <summary>
        /// Generates a new RFC 9562 compliant UUIDv7 using the current UTC timestamp in milliseconds.
        /// </summary>
        /// <returns>A time-ordered <see cref="Guid"/>.</returns>
        public static Guid NewUuidV7()
        {
            Span<byte> bytes = stackalloc byte[16];
            RandomNumberGenerator.Fill(bytes);

            var unixTimeMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // 48-bit big-endian Unix timestamp in milliseconds
            bytes[0] = (byte)((unixTimeMs >> 40) & 0xFF);
            bytes[1] = (byte)((unixTimeMs >> 32) & 0xFF);
            bytes[2] = (byte)((unixTimeMs >> 24) & 0xFF);
            bytes[3] = (byte)((unixTimeMs >> 16) & 0xFF);
            bytes[4] = (byte)((unixTimeMs >> 8) & 0xFF);
            bytes[5] = (byte)(unixTimeMs & 0xFF);

            // Version 7 (0111)
            bytes[6] = (byte)((bytes[6] & 0x0F) | 0x70);

            // Variant RFC 4122/9562 (10xx)
            bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);

            return new Guid(bytes, bigEndian: true);
        }
    }
}
