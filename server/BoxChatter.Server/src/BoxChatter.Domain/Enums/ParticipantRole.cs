using System.Text.Json.Serialization;

namespace BoxChatter.Domain.Enums
{
    /// <summary>
    /// Defines the role of a participant within a conversation.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ParticipantRole
    {
        /// <summary>
        /// Standard conversation member.
        /// </summary>
        Member = 0,

        /// <summary>
        /// Group administrator with management permissions.
        /// </summary>
        Admin = 1
    }
}
