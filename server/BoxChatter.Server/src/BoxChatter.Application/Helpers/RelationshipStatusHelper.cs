using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;

namespace BoxChatter.Application.Helpers
{
    /// <summary>
    /// Resolves directional relationship states from persisted <see cref="Friendship"/> records.
    /// </summary>
    public static class RelationshipStatusHelper
    {
        /// <summary>
        /// Maps a bidirectional <see cref="Friendship"/> entity into a viewer-relative <see cref="RelationshipStatus"/>.
        /// </summary>
        /// <param name="currentUserId">The authenticated viewer's user ID.</param>
        /// <param name="targetUserId">The target user's ID.</param>
        /// <param name="friendship">The friendship record between the two users, if any.</param>
        /// <returns>The resolved relationship status and optional friendship ID.</returns>
        public static (RelationshipStatus Status, Guid? FriendshipId) Resolve(
            Guid currentUserId,
            Guid targetUserId,
            Friendship? friendship)
        {
            if (currentUserId == targetUserId)
            {
                return (RelationshipStatus.Self, null);
            }

            if (friendship is null)
            {
                return (RelationshipStatus.None, null);
            }

            return friendship.Status switch
            {
                FriendshipStatus.Accepted => (RelationshipStatus.Friends, friendship.Id),
                FriendshipStatus.Pending => friendship.RequesterId == currentUserId
                    ? (RelationshipStatus.PendingSent, friendship.Id)
                    : (RelationshipStatus.PendingReceived, friendship.Id),
                FriendshipStatus.Blocked when friendship.RequesterId == currentUserId
                    => (RelationshipStatus.BlockedByMe, friendship.Id),
                _ => (RelationshipStatus.None, null)
            };
        }

        /// <summary>
        /// Determines whether the target user has blocked the current viewer.
        /// </summary>
        /// <param name="currentUserId">The authenticated viewer's user ID.</param>
        /// <param name="friendship">The friendship record between the two users, if any.</param>
        /// <returns><c>true</c> if the target user blocked the current viewer; otherwise, <c>false</c>.</returns>
        public static bool IsBlockedByTarget(Guid currentUserId, Friendship? friendship)
        {
            return friendship is not null
                && friendship.Status == FriendshipStatus.Blocked
                && friendship.AddresseeId == currentUserId;
        }
    }
}
