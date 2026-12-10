using BoxChatter.Domain.Enums;

namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a user-authored post in the News Feed or on a profile wall.
    /// </summary>
    public class Post : BaseEntity
    {
        /// <summary>
        /// Gets or sets the identifier of the user who authored the post.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Gets or sets the optional text content of the post.
        /// </summary>
        public string? Content { get; set; }

        /// <summary>
        /// Gets or sets the audience privacy level for the post.
        /// </summary>
        public PostPrivacy Privacy { get; set; } = PostPrivacy.Public;

        /// <summary>
        /// Gets or sets a value indicating whether the post has been soft-deleted.
        /// </summary>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the post was soft-deleted, if applicable.
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the post was last updated, if applicable.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets the optional external feed source type (e.g., <c>"Rss"</c>).
        /// </summary>
        public string? ExternalSource { get; set; }

        /// <summary>
        /// Gets or sets the optional display name of the external source (e.g., <c>"VnExpress Số hóa"</c>).
        /// </summary>
        public string? ExternalSourceName { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the item in the external source for deduplication.
        /// </summary>
        public string? ExternalPostId { get; set; }

        /// <summary>
        /// Gets or sets the canonical URL of the original external article.
        /// </summary>
        public string? ExternalUrl { get; set; }

        /// <summary>
        /// Gets or sets the author user navigation property.
        /// </summary>
        public User User { get; set; } = null!;

        /// <summary>
        /// Gets or sets the collection of media items attached to this post.
        /// </summary>
        public ICollection<PostMedia> MediaItems { get; set; } = new List<PostMedia>();

        /// <summary>
        /// Gets or sets the collection of likes on this post.
        /// </summary>
        public ICollection<PostLike> Likes { get; set; } = new List<PostLike>();

        /// <summary>
        /// Gets or sets the collection of comments on this post.
        /// </summary>
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
}
