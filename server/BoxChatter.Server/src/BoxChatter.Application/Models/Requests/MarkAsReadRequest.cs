namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for marking a conversation as read up to a specific message.
    /// </summary>
    public class MarkAsReadRequest
    {
        /// <summary>
        /// Gets or sets the identifier of the latest message read by the user.
        /// </summary>
        public Guid MessageId { get; set; }
    }
}
