namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a user's like on a <see cref="Post"/> with a composite key of (PostId, UserId).
    /// </summary>
    public class PostLike
    {
        /// <summary>
        /// Gets or sets the liked post identifier.
        /// </summary>
        public Guid PostId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the user who liked the post.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the like was created.
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the liked post navigation property.
        /// </summary>
        public Post Post { get; set; } = null!;

        /// <summary>
        /// Gets or sets the liking user navigation property.
        /// </summary>
        public User User { get; set; } = null!;
    }
}
