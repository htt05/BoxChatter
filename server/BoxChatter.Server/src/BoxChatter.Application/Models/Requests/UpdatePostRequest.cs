using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for updating an existing post's content, privacy, and media attachments.
    /// </summary>
    public class UpdatePostRequest
    {
        /// <summary>
        /// Gets or sets the updated text content of the post (max 5000 characters).
        /// </summary>
        public string? Content { get; set; }

        /// <summary>
        /// Gets or sets the updated audience privacy level.
        /// </summary>
        public PostPrivacy Privacy { get; set; } = PostPrivacy.Public;

        /// <summary>
        /// Gets or sets the desired final list of media items for the post (max 10).
        /// </summary>
        public List<PostMediaItemRequest> MediaItems { get; set; } = new();
    }
}
