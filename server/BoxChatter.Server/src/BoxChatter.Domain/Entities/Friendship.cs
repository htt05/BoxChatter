using BoxChatter.Domain.Enums;

namespace BoxChatter.Domain.Entities
{
    /// <summary>
    /// Represents a directional friendship, pending request, or block relationship between two users.
    /// </summary>
    public class Friendship : BaseEntity
    {
        /// <summary>
        /// Gets or sets the identifier of the user who initiated the request or block.
        /// </summary>
        public Guid RequesterId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the target user receiving the request or block.
        /// </summary>
        public Guid AddresseeId { get; set; }

        /// <summary>
        /// Gets or sets the current status of the relationship.
        /// </summary>
        public FriendshipStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the relationship was last updated.
        /// </summary>
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the requester navigation entity.
        /// </summary>
        public User Requester { get; set; } = null!;

        /// <summary>
        /// Gets or sets the addressee navigation entity.
        /// </summary>
        public User Addressee { get; set; } = null!;
    }
}
