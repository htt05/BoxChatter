using System.Text.Json.Serialization;

namespace BoxChatter.Domain.Enums
{
    /// <summary>
    /// Defines the type of media attached to a post.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum MediaType
    {
        /// <summary>
        /// Static or animated image asset.
        /// </summary>
        Image = 0,

        /// <summary>
        /// Video asset.
        /// </summary>
        Video = 1
    }
}
