namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a cursor-paginated list of notifications along with the total unread count.
    /// </summary>
    public class NotificationPagedResponse
    {
        /// <summary>
        /// Gets or sets the notification items in the current page.
        /// </summary>
        public IReadOnlyList<NotificationResponse> Items { get; set; } = Array.Empty<NotificationResponse>();

        /// <summary>
        /// Gets or sets the Base64Url composite cursor for fetching the next page.
        /// </summary>
        public string? NextCursor { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether more notifications are available.
        /// </summary>
        public bool HasMore { get; set; }

        /// <summary>
        /// Gets or sets the recipient's total unread notifications count.
        /// </summary>
        public int UnreadCount { get; set; }
    }
}
