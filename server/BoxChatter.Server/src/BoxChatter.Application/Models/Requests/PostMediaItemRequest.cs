using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Represents a media attachment item submitted when creating or updating a post.
    /// </summary>
    public class PostMediaItemRequest
    {
        /// <summary>
        /// Gets or sets the optional existing media identifier (preserved on post edit).
        /// </summary>
        public Guid? Id { get; set; }

        /// <summary>
        /// Gets or sets the uploaded media URL.
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the storage provider public identifier.
        /// </summary>
        public string? PublicId { get; set; }

        /// <summary>
        /// Gets or sets the media type.
        /// </summary>
        public MediaType MediaType { get; set; } = MediaType.Image;

        /// <summary>
        /// Gets or sets the optional media width in pixels.
        /// </summary>
        public int? Width { get; set; }

        /// <summary>
        /// Gets or sets the optional media height in pixels.
        /// </summary>
        public int? Height { get; set; }

        /// <summary>
        /// Gets or sets the zero-based sort order (0..9).
        /// </summary>
        public int SortOrder { get; set; }
    }
}
