namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// API response returned after uploading a media asset or chat attachment.
    /// </summary>
    public class MediaUploadResponse
    {
        /// <summary>
        /// Gets or sets the publicly accessible URL of the uploaded file.
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the storage public identifier for cleanup operations.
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
        /// Gets or sets the media type (<c>image</c> or <c>file</c>).
        /// </summary>
        public string MediaType { get; set; } = "image";
    }
}
