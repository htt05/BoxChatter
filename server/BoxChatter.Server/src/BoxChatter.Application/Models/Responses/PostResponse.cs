using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a post with author summary, ordered media, and engagement counts tailored to the viewer.
    /// </summary>
    public class PostResponse
    {
        /// <summary>
        /// Gets or sets the unique post identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the post author details.
        /// </summary>
        public PostAuthorResponse Author { get; set; } = new();

        /// <summary>
        /// Gets or sets the optional text content of the post.
        /// </summary>
        public string? Content { get; set; }

        /// <summary>
        /// Gets or sets the post privacy setting.
        /// </summary>
        public PostPrivacy Privacy { get; set; }

        /// <summary>
        /// Gets or sets the ordered list of attached media items.
        /// </summary>
        public IReadOnlyList<PostMediaResponse> MediaItems { get; set; } = Array.Empty<PostMediaResponse>();

        /// <summary>
        /// Gets or sets the total number of likes on this post.
        /// </summary>
        public int LikesCount { get; set; }

        /// <summary>
        /// Gets or sets the total number of non-deleted comments on this post.
        /// </summary>
        public int CommentsCount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the current viewer has liked this post.
        /// </summary>
        public bool IsLiked { get; set; }

        /// <summary>
        /// Gets or sets the UTC creation timestamp.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the optional UTC last-updated timestamp.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets the optional external source type (e.g., <c>"Rss"</c>).
        /// </summary>
        public string? ExternalSource { get; set; }

        /// <summary>
        /// Gets or sets the optional display name of the external source.
        /// </summary>
        public string? ExternalSourceName { get; set; }

        /// <summary>
        /// Gets or sets the optional canonical URL of the original external article.
        /// </summary>
        public string? ExternalUrl { get; set; }
    }
}
