namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Lightweight user summary representing the actor who triggered a notification.
    /// </summary>
    public class NotificationActorResponse
    {
        /// <summary>
        /// Gets or sets the actor's unique user identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the actor's username.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the actor's display full name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the actor's optional avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }
    }
}
