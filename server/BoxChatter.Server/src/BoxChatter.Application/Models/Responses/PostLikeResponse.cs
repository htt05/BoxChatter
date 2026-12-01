namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents the updated like state after toggling a like on a post.
    /// </summary>
    public class PostLikeResponse
    {
        /// <summary>
        /// Gets or sets a value indicating whether the current user likes the post.
        /// </summary>
        public bool IsLiked { get; set; }

        /// <summary>
        /// Gets or sets the updated total likes count for the post.
        /// </summary>
        public int LikesCount { get; set; }
    }
}
