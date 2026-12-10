namespace BoxChatter.Domain.Enums
{
    /// <summary>
    /// Represents the persisted state of a friendship record between two users.
    /// </summary>
    public enum FriendshipStatus
    {
        /// <summary>
        /// A friend request has been sent and is awaiting response.
        /// </summary>
        Pending = 0,

        /// <summary>
        /// Both users are confirmed friends.
        /// </summary>
        Accepted = 1,

        /// <summary>
        /// The requester has blocked the addressee.
        /// </summary>
        Blocked = 2
    }
}
