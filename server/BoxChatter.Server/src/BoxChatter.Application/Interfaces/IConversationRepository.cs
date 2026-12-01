using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines data access operations for <see cref="Conversation"/> and <see cref="ConversationParticipant"/> entities.
    /// </summary>
    public interface IConversationRepository : IGenericRepository<Conversation>
    {
        /// <summary>
        /// Retrieves all conversations the specified user participates in, ordered by most recently updated.
        /// </summary>
        /// <param name="userId">The authenticated user's identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of projected conversation responses.</returns>
        Task<IReadOnlyList<ConversationResponse>> GetUserConversationsAsync(
            Guid userId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a single projected conversation response for the specified viewer.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="viewerId">The viewing participant's user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The projected <see cref="ConversationResponse"/> if found; otherwise, <c>null</c>.</returns>
        Task<ConversationResponse?> GetConversationResponseByIdAsync(
            Guid conversationId,
            Guid viewerId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Finds an existing direct conversation connecting exactly two users.
        /// </summary>
        /// <param name="userAId">The first user identifier.</param>
        /// <param name="userBId">The second user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The matching <see cref="Conversation"/> if it exists; otherwise, <c>null</c>.</returns>
        Task<Conversation?> GetDirectConversationAsync(
            Guid userAId,
            Guid userBId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a conversation entity with its participants loaded.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The <see cref="Conversation"/> with participants if found; otherwise, <c>null</c>.</returns>
        Task<Conversation?> GetByIdWithParticipantsAsync(
            Guid conversationId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves all conversation identifiers that the specified user belongs to.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of conversation identifiers.</returns>
        Task<IReadOnlyList<Guid>> GetUserConversationIdsAsync(
            Guid userId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the participant record for a user within a conversation.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="userId">The user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The <see cref="ConversationParticipant"/> record if found; otherwise, <c>null</c>.</returns>
        Task<ConversationParticipant?> GetParticipantAsync(
            Guid conversationId,
            Guid userId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves all participant user identifiers for a conversation.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A read-only list of participant user identifiers.</returns>
        Task<IReadOnlyList<Guid>> GetParticipantUserIdsAsync(
            Guid conversationId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds a new participant record to the context.
        /// </summary>
        /// <param name="participant">The participant entity to add.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task AddParticipantAsync(
            ConversationParticipant participant,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a participant record from the context.
        /// </summary>
        /// <param name="participant">The participant entity to remove.</param>
        void RemoveParticipant(ConversationParticipant participant);

        /// <summary>
        /// Deletes a conversation and all its messages atomically (used when the last member leaves a group).
        /// </summary>
        /// <param name="conversation">The conversation entity to remove.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task DeleteConversationWithMessagesAsync(
            Conversation conversation,
            CancellationToken cancellationToken = default);
    }
}
