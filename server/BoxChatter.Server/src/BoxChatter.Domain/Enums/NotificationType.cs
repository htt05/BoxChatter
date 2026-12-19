using System.Text.Json.Serialization;

namespace BoxChatter.Domain.Enums
{
    /// <summary>
    /// Defines the category of an interactive user notification.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum NotificationType
    {
        /// <summary>
        /// A user sent a friend request to the recipient.
        /// </summary>
        FriendRequest = 0,

        /// <summary>
        /// A user accepted the recipient's friend request.
        /// </summary>
        FriendAccepted = 1,

        /// <summary>
        /// A user liked one of the recipient's posts.
        /// </summary>
        Like = 2,

        /// <summary>
        /// A user commented on one of the recipient's posts.
        /// </summary>
        Comment = 3,

        /// <summary>
        /// A user replied to one of the recipient's comments.
        /// </summary>
        CommentReply = 4,

        /// <summary>
        /// A friend's voice call was missed by the recipient.
        /// </summary>
        MissedCall = 5
    }
}
