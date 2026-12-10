namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for updating the authenticated user's profile details and media URLs.
    /// </summary>
    public class UpdateProfileRequest
    {
        /// <summary>
        /// Gets or sets the user's updated display name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional biography text.
        /// </summary>
        public string? Bio { get; set; }

        /// <summary>
        /// Gets or sets the optional avatar image URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional storage public ID for the avatar image.
        /// </summary>
        public string? AvatarPublicId { get; set; }

        /// <summary>
        /// Gets or sets the optional cover image URL.
        /// </summary>
        public string? CoverUrl { get; set; }

        /// <summary>
        /// Gets or sets the optional storage public ID for the cover image.
        /// </summary>
        public string? CoverPublicId { get; set; }
    }
}
