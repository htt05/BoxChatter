using BoxChatter.Domain.Enums;

namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a real-time and persisted user notification triggered by social interactions.
    /// </summary>
    public class Notification : BaseEntity
    {
        /// <summary>
        /// Gets or sets the identifier of the user who receives the notification.
        /// </summary>
        public Guid RecipientId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the user who triggered the notification.
        /// </summary>
        public Guid ActorId { get; set; }

        /// <summary>
        /// Gets or sets the notification category.
        /// </summary>
        public NotificationType Type { get; set; }

        /// <summary>
        /// Gets or sets the primary target identifier (e.g., PostId for Like/Comment/Reply, ActorId for Friend events).
        /// </summary>
        public Guid ReferenceId { get; set; }

        /// <summary>
        /// Gets or sets the optional secondary target identifier (e.g., CommentId for Comment/CommentReply).
        /// </summary>
        public Guid? SecondaryReferenceId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the recipient has read this notification.
        /// </summary>
        public bool IsRead { get; set; }

        /// <summary>
        /// Gets or sets the navigation property to the recipient user.
        /// </summary>
        public User Recipient { get; set; } = null!;

        /// <summary>
        /// Gets or sets the navigation property to the actor user.
        /// </summary>
        public User Actor { get; set; } = null!;
    }
}
