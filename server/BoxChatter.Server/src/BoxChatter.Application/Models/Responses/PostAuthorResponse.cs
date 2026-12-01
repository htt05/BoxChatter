namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Lightweight author projection embedded in post and comment responses.
    /// </summary>
    public class PostAuthorResponse
    {
        /// <summary>
        /// Gets or sets the author's unique user identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the author's username.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the author's display full name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the author's optional avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the author is currently online.
        /// </summary>
        public bool IsOnline { get; set; }
    }
}
