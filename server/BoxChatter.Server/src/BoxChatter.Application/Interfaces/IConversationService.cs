using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Provides business operations for managing direct and group conversations.
    /// </summary>
    public interface IConversationService
    {
        /// <summary>
        /// Retrieves all conversations for the authenticated user sorted by most recent activity.
        /// </summary>
        Task<IReadOnlyList<ConversationResponse>> GetConversationsAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a single conversation by identifier for an authorized participant.
        /// </summary>
        Task<ConversationResponse> GetConversationByIdAsync(
            Guid currentUserId,
            Guid conversationId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets an existing direct conversation with <paramref name="targetUserId"/> or creates a new one.
        /// </summary>
        /// <returns>A tuple containing the conversation response and whether it was newly created.</returns>
        Task<(ConversationResponse Conversation, bool IsCreated)> GetOrCreateDirectConversationAsync(
            Guid currentUserId,
            Guid targetUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a new group conversation with at least 3 total participants.
        /// </summary>
        Task<ConversationResponse> CreateGroupConversationAsync(
            Guid currentUserId,
            CreateGroupConversationRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the name or avatar of a group conversation (Admin only).
        /// </summary>
        Task<ConversationResponse> UpdateGroupConversationAsync(
            Guid currentUserId,
            Guid conversationId,
            UpdateGroupConversationRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds one or more users to an existing group conversation (Admin only).
        /// </summary>
        Task<ConversationResponse> AddParticipantsAsync(
            Guid currentUserId,
            Guid conversationId,
            AddParticipantsRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a participant from a group conversation (Admin kick or self-leave),
        /// transferring Admin role or deleting the group if needed.
        /// </summary>
        Task RemoveParticipantAsync(
            Guid currentUserId,
            Guid conversationId,
            Guid targetUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the current user's read receipt in a conversation and notifies participants.
        /// </summary>
        Task MarkAsReadAsync(
            Guid currentUserId,
            Guid conversationId,
            Guid messageId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the public summary of the BoxChatter AI bot user.
        /// </summary>
        Task<UserSummaryResponse?> GetAiBotProfileAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets or creates the 1-1 direct conversation between the current user and the BoxChatter AI bot.
        /// </summary>
        Task<(ConversationResponse Conversation, bool IsCreated)> GetOrCreateAiBotConversationAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the shared theme color of a conversation and broadcasts the change to all participants.
        /// </summary>
        Task<ConversationResponse> UpdateConversationThemeAsync(
            Guid currentUserId,
            Guid conversationId,
            UpdateConversationThemeRequest request,
            CancellationToken cancellationToken = default);
    }
}
