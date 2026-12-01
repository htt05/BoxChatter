namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for editing an existing comment's content.
    /// </summary>
    public class UpdateCommentRequest
    {
        /// <summary>
        /// Gets or sets the updated comment text content (1..1000 characters).
        /// </summary>
        public string Content { get; set; } = string.Empty;
    }
}
