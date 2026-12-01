using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents a media attachment returned as part of a <see cref="PostResponse"/>.
    /// </summary>
    public class PostMediaResponse
    {
        /// <summary>
        /// Gets or sets the unique media identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the public URL of the media asset.
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the storage provider public identifier.
        /// </summary>
        public string? PublicId { get; set; }

        /// <summary>
        /// Gets or sets the media type.
        /// </summary>
        public MediaType MediaType { get; set; }

        /// <summary>
        /// Gets or sets the optional media width in pixels.
        /// </summary>
        public int? Width { get; set; }

        /// <summary>
        /// Gets or sets the optional media height in pixels.
        /// </summary>
        public int? Height { get; set; }

        /// <summary>
        /// Gets or sets the zero-based display order.
        /// </summary>
        public int SortOrder { get; set; }
    }
}
