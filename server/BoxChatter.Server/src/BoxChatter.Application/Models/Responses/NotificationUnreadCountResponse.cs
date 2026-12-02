namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents the recipient's current total unread notifications count.
    /// </summary>
    public class NotificationUnreadCountResponse
    {
        /// <summary>
        /// Gets or sets the total number of unread notifications.
        /// </summary>
        public int UnreadCount { get; set; }
    }
}
