using System.Text.Json.Serialization;

namespace BoxChatter.Domain.Enums
{
    /// <summary>
    /// Defines the type of a chat conversation.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ConversationType
    {
        /// <summary>
        /// One-to-one direct conversation between two users.
        /// </summary>
        Direct = 0,

        /// <summary>
        /// Multi-user group conversation.
        /// </summary>
        Group = 1
    }
}
