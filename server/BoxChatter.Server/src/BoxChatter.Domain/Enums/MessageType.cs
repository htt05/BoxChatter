using System.Text.Json.Serialization;

namespace BoxChatter.Domain.Enums
{
    /// <summary>
    /// Defines the content type of a chat message.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum MessageType
    {
        /// <summary>
        /// Plain text message.
        /// </summary>
        Text = 0,

        /// <summary>
        /// Image attachment message with optional caption.
        /// </summary>
        Image = 1,

        /// <summary>
        /// General file attachment message.
        /// </summary>
        File = 2,

        /// <summary>
        /// System-generated event message (e.g., group creation or membership changes).
        /// </summary>
        System = 3,

        /// <summary>
        /// Voice call summary card linked to a <see cref="Entities.Call"/> record.
        /// </summary>
        Call = 4
    }
}
