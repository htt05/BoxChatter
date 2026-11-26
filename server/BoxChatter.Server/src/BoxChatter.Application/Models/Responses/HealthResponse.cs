namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents the system health status response returned by the health check endpoint.
    /// </summary>
    public class HealthResponse
    {
        /// <summary>
        /// Gets or sets the overall service status (e.g., <c>Healthy</c> or <c>Unhealthy</c>).
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the database connectivity status (e.g., <c>Connected</c> or <c>Disconnected</c>).
        /// </summary>
        public string Database { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the current hosting environment name.
        /// </summary>
        public string Environment { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the UTC timestamp when the health check was evaluated.
        /// </summary>
        public DateTime TimestampUtc { get; set; }
    }
}
