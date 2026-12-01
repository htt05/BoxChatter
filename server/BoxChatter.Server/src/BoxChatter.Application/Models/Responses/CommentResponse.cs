namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a comment or reply on a post, including optional preview replies for root comments.
    /// </summary>
    public class CommentResponse
    {
        /// <summary>
        /// Gets or sets the unique comment identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the parent post identifier.
        /// </summary>
        public Guid PostId { get; set; }

        /// <summary>
        /// Gets or sets the optional parent comment identifier (<c>null</c> for root comments).
        /// </summary>
        public Guid? ParentCommentId { get; set; }

        /// <summary>
        /// Gets or sets the comment author summary.
        /// </summary>
        public PostAuthorResponse Author { get; set; } = new();

        /// <summary>
        /// Gets or sets the comment text content.
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the UTC creation timestamp.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the optional UTC last-updated timestamp.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets the total number of direct replies to this root comment.
        /// </summary>
        public int RepliesCount { get; set; }

        /// <summary>
        /// Gets or sets up to 3 preview replies for root comments.
        /// </summary>
        public IReadOnlyList<CommentResponse> Replies { get; set; } = Array.Empty<CommentResponse>();
    }
}
