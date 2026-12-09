namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for updating the shared theme color of a conversation.
    /// </summary>
    public class UpdateConversationThemeRequest
    {
        /// <summary>
        /// Gets or sets the hex color code (e.g., <c>#3b82f6</c>).
        /// </summary>
        public string ThemeColor { get; set; } = string.Empty;
    }
}
