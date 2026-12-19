namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a single STUN or TURN ICE server entry returned to WebRTC clients.
    /// </summary>
    public class IceServerItemResponse
    {
        /// <summary>
        /// Gets or sets one or more ICE server URLs sharing the same credentials.
        /// </summary>
        public IReadOnlyList<string> Urls { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Gets or sets the optional TURN username.
        /// </summary>
        public string? Username { get; set; }

        /// <summary>
        /// Gets or sets the optional TURN credential.
        /// </summary>
        public string? Credential { get; set; }
    }

    /// <summary>
    /// Response payload containing ICE servers and credential TTL for WebRTC setup.
    /// </summary>
    public class IceServersResponse
    {
        /// <summary>
        /// Gets or sets the list of ICE servers available to the client.
        /// </summary>
        public IReadOnlyList<IceServerItemResponse> IceServers { get; set; } = Array.Empty<IceServerItemResponse>();

        /// <summary>
        /// Gets or sets the credential TTL in seconds.
        /// </summary>
        public int TtlSeconds { get; set; }
    }
}
