namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents the storage result of an uploaded media asset.
    /// </summary>
    public class MediaUploadResult
    {
        /// <summary>
        /// Gets or sets the publicly accessible URL of the uploaded asset.
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the storage provider identifier used to delete the asset later.
        /// </summary>
        public string PublicId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the image width in pixels, if applicable.
        /// </summary>
        public int? Width { get; set; }

        /// <summary>
        /// Gets or sets the image height in pixels, if applicable.
        /// </summary>
        public int? Height { get; set; }

        /// <summary>
        /// Gets or sets the normalized file format or extension without leading dot.
        /// </summary>
        public string Format { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the file size in bytes.
        /// </summary>
        public long Bytes { get; set; }

        /// <summary>
        /// Gets or sets the media category type (<c>image</c> or <c>file</c>).
        /// </summary>
        public string MediaType { get; set; } = "image";
    }
}
