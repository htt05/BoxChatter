namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Coordinates background AI response streaming, concurrency locking, and persistence.
    /// </summary>
    public interface IAiStreamCoordinator
    {
        /// <summary>
        /// Checks whether an AI response stream is currently active for the given conversation.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <returns><c>true</c> if a stream is currently in progress; otherwise, <c>false</c>.</returns>
        bool IsStreaming(Guid conversationId);

        /// <summary>
        /// Queues an asynchronous background task to stream and persist an AI reply.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="triggeringUserId">The user who sent the prompt message.</param>
        void EnqueueReply(Guid conversationId, Guid triggeringUserId);
    }
}
