using System.Text.Json.Serialization;

namespace BoxChatter.Domain.Enums
{
    /// <summary>
    /// Represents the directional relationship status between the current user and a target user.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RelationshipStatus
    {
        /// <summary>
        /// The target user is the current user themselves.
        /// </summary>
        Self = 0,

        /// <summary>
        /// No relationship exists between the users.
        /// </summary>
        None = 1,

        /// <summary>
        /// The current user has sent a pending friend request to the target user.
        /// </summary>
        PendingSent = 2,

        /// <summary>
        /// The current user has received a pending friend request from the target user.
        /// </summary>
        PendingReceived = 3,

        /// <summary>
        /// Both users are confirmed friends.
        /// </summary>
        Friends = 4,

        /// <summary>
        /// The current user has blocked the target user.
        /// </summary>
        BlockedByMe = 5
    }
}
