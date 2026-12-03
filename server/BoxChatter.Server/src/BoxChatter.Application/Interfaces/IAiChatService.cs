namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Represents a single conversational turn passed to an LLM provider.
    /// </summary>
    /// <param name="Role">The role of the speaker (<c>user</c> or <c>model</c>).</param>
    /// <param name="Content">The text content of the message.</param>
    public sealed record AiChatTurn(string Role, string Content);

    /// <summary>
    /// Defines an abstraction for streaming AI chatbot responses from an LLM provider.
    /// </summary>
    public interface IAiChatService
    {
        /// <summary>
        /// Streams generated response chunks from the configured LLM provider.
        /// </summary>
        /// <param name="systemPrompt">The system instruction prepended to the conversation.</param>
        /// <param name="history">Ordered list of recent conversation turns.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation or timeout.</param>
        /// <returns>An asynchronous stream of text chunks.</returns>
        IAsyncEnumerable<string> StreamReplyAsync(
            string systemPrompt,
            IReadOnlyList<AiChatTurn> history,
            CancellationToken cancellationToken = default);
    }
}
