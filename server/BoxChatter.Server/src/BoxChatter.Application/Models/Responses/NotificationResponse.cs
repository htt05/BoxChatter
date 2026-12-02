using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a notification item returned by the REST API and real-time SignalR hub.
    /// </summary>
    public class NotificationResponse
    {
        /// <summary>
        /// Gets or sets the unique notification identifier (UUIDv7).
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the notification category.
        /// </summary>
        public NotificationType Type { get; set; }

        /// <summary>
        /// Gets or sets the primary target identifier for client-side navigation.
        /// </summary>
        public Guid ReferenceId { get; set; }

        /// <summary>
        /// Gets or sets the optional secondary target identifier (e.g., CommentId).
        /// </summary>
        public Guid? SecondaryReferenceId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the notification has been read.
        /// </summary>
        public bool IsRead { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the notification was created or last updated.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the actor who triggered this notification.
        /// </summary>
        public NotificationActorResponse Actor { get; set; } = new();
    }
}
