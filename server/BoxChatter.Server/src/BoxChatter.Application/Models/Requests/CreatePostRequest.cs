using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for creating a new post.
    /// </summary>
    public class CreatePostRequest
    {
        /// <summary>
        /// Gets or sets the optional text content of the post (max 5000 characters).
        /// </summary>
        public string? Content { get; set; }

        /// <summary>
        /// Gets or sets the audience privacy level for the post.
        /// </summary>
        public PostPrivacy Privacy { get; set; } = PostPrivacy.Public;

        /// <summary>
        /// Gets or sets the list of media items attached to the post (max 10).
        /// </summary>
        public List<PostMediaItemRequest> MediaItems { get; set; } = new();
    }
}
