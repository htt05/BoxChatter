using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Requests short-lived WebRTC ICE server credentials from Cloudflare Realtime TURN.
    /// </summary>
    public interface ICloudflareTurnClient
    {
        /// <summary>
        /// Gets a value indicating whether Cloudflare TURN key ID and API token are configured.
        /// </summary>
        bool IsConfigured { get; }

        /// <summary>
        /// Generates time-limited STUN/TURN ICE server credentials from Cloudflare Realtime TURN.
        /// Returns <c>null</c> when unconfigured or when the upstream request fails so callers can fall back gracefully.
        /// </summary>
        Task<IceServersResponse?> GenerateIceServersAsync(
            Guid userId,
            int ttlSeconds,
            CancellationToken cancellationToken = default);
    }
}
