namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Represents minimal sender details attached to a chat message.
    /// </summary>
    public class MessageSenderResponse
    {
        /// <summary>
        /// Gets or sets the sender's user identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the sender's username.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the sender's full name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the sender's avatar URL.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the sender is an AI chatbot.
        /// </summary>
        public bool IsBot { get; set; }
    }
}
