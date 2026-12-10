namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for creating a root comment or reply on a post.
    /// </summary>
    public class CreateCommentRequest
    {
        /// <summary>
        /// Gets or sets the comment text content (1..1000 characters).
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional parent comment identifier when replying to an existing comment.
        /// </summary>
        public Guid? ParentCommentId { get; set; }
    }
}
