namespace BoxChatter.Application.Models.Settings
{
    /// <summary>
    /// Configuration settings for the integrated AI chatbot assistant.
    /// </summary>
    public class AiSettings
    {
        /// <summary>
        /// The configuration section name in <c>appsettings.json</c>.
        /// </summary>
        public const string SectionName = "AiSettings";

        /// <summary>
        /// Gets or sets a value indicating whether the AI chatbot feature is enabled.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Gets or sets the primary AI provider name (e.g., <c>Gemini</c>).
        /// </summary>
        public string Provider { get; set; } = "Gemini";

        /// <summary>
        /// Gets or sets the primary LLM API key (stored in User Secrets or environment variables).
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the primary LLM model identifier.
        /// </summary>
        public string Model { get; set; } = "gemini-3.5-flash-lite";

        /// <summary>
        /// Gets or sets the base URL for the Gemini API.
        /// </summary>
        public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com";

        /// <summary>
        /// Gets or sets the optional fallback AI provider name (e.g., <c>Groq</c>).
        /// </summary>
        public string FallbackProvider { get; set; } = "Groq";

        /// <summary>
        /// Gets or sets the optional fallback LLM API key.
        /// </summary>
        public string FallbackApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional fallback LLM model identifier.
        /// </summary>
        public string FallbackModel { get; set; } = "llama-3.3-70b-versatile";

        /// <summary>
        /// Gets or sets the base URL for the fallback OpenAI-compatible API.
        /// </summary>
        public string FallbackBaseUrl { get; set; } = "https://api.groq.com/openai/v1";

        /// <summary>
        /// Gets or sets the fixed system user identifier representing the AI bot in the <c>Users</c> table.
        /// </summary>
        public Guid BotUserId { get; set; } = Guid.Parse("01900000-0000-7000-8000-000000000001");

        /// <summary>
        /// Gets or sets the system prompt prepended to every AI conversation turn.
        /// </summary>
        public string SystemPrompt { get; set; } =
            "Bạn là trợ lý AI của ứng dụng BoxChatter. Hãy trả lời ngắn gọn, thân thiện, hữu ích bằng tiếng Việt (hoặc theo ngôn ngữ người dùng sử dụng).";

        /// <summary>
        /// Gets or sets the maximum number of recent messages included as context window.
        /// </summary>
        public int ContextMessageLimit { get; set; } = 10;

        /// <summary>
        /// Gets or sets the maximum allowed character length of a user message sent to the AI bot.
        /// </summary>
        public int MaxInputLength { get; set; } = 2000;

        /// <summary>
        /// Gets or sets the HTTP streaming timeout in seconds for AI provider calls.
        /// </summary>
        public int TimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Gets or sets the maximum number of AI messages a user can send per minute.
        /// </summary>
        public int RequestsPerMinute { get; set; } = 10;

        /// <summary>
        /// Gets or sets the maximum number of AI messages a user can send per UTC day.
        /// </summary>
        public int RequestsPerDay { get; set; } = 100;

        /// <summary>
        /// Gets a value indicating whether the primary provider API key is configured.
        /// </summary>
        public bool IsConfigured =>
            Enabled
            && !string.IsNullOrWhiteSpace(ApiKey)
            && !ApiKey.StartsWith('<');

        /// <summary>
        /// Gets a value indicating whether the fallback provider API key is configured.
        /// </summary>
        public bool IsFallbackConfigured =>
            Enabled
            && !string.IsNullOrWhiteSpace(FallbackApiKey)
            && !FallbackApiKey.StartsWith('<');
    }
}
