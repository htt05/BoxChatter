using System.Text.Json.Serialization;

namespace BoxChatter.Domain.Enums
{
    /// <summary>
    /// Defines the visibility audience for a user post.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PostPrivacy
    {
        /// <summary>
        /// Visible to all authenticated users (excluding blocked relationships).
        /// </summary>
        Public = 0,

        /// <summary>
        /// Visible only to the author and accepted friends.
        /// </summary>
        Friends = 1,

        /// <summary>
        /// Visible only to the post author.
        /// </summary>
        OnlyMe = 2
    }
}
