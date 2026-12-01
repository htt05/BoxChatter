namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a comment or reply on a <see cref="Post"/> (supports 2-level hierarchy).
    /// </summary>
    public class Comment : BaseEntity
    {
        /// <summary>
        /// Gets or sets the identifier of the post being commented on.
        /// </summary>
        public Guid PostId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the comment author.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Gets or sets the optional parent comment identifier for replies (null for root comments).
        /// </summary>
        public Guid? ParentCommentId { get; set; }

        /// <summary>
        /// Gets or sets the comment text content.
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the comment has been soft-deleted.
        /// </summary>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the comment was soft-deleted, if applicable.
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the comment was last updated, if applicable.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets the post navigation property.
        /// </summary>
        public Post Post { get; set; } = null!;

        /// <summary>
        /// Gets or sets the author user navigation property.
        /// </summary>
        public User User { get; set; } = null!;

        /// <summary>
        /// Gets or sets the parent comment navigation property, if this comment is a reply.
        /// </summary>
        public Comment? ParentComment { get; set; }

        /// <summary>
        /// Gets or sets the collection of child replies to this comment.
        /// </summary>
        public ICollection<Comment> Replies { get; set; } = new List<Comment>();
    }
}
