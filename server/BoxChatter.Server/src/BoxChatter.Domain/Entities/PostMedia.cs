using BoxChatter.Domain.Enums;

namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a media attachment belonging to a <see cref="Post"/>.
    /// </summary>
    public class PostMedia
    {
        /// <summary>
        /// Gets or sets the unique identifier of the media item (UUIDv7).
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the parent post.
        /// </summary>
        public Guid PostId { get; set; }

        /// <summary>
        /// Gets or sets the public URL of the uploaded media asset.
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the storage provider public identifier used for cleanup on update/delete.
        /// </summary>
        public string? PublicId { get; set; }

        /// <summary>
        /// Gets or sets the media type.
        /// </summary>
        public MediaType MediaType { get; set; } = MediaType.Image;

        /// <summary>
        /// Gets or sets the optional image/video width in pixels.
        /// </summary>
        public int? Width { get; set; }

        /// <summary>
        /// Gets or sets the optional image/video height in pixels.
        /// </summary>
        public int? Height { get; set; }

        /// <summary>
        /// Gets or sets the zero-based display order within the post (0..9).
        /// </summary>
        public int SortOrder { get; set; }

        /// <summary>
        /// Gets or sets the parent post navigation property.
        /// </summary>
        public Post Post { get; set; } = null!;
    }
}
