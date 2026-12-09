using BoxChatter.API.Hubs;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using Microsoft.AspNetCore.SignalR;

namespace BoxChatter.API.Services
{
    /// <summary>
    /// SignalR-backed implementation of <see cref="IChatNotifier"/> targeting <see cref="ChatterHub"/>.
    /// </summary>
    public sealed class SignalRChatNotifier : IChatNotifier
    {
        private readonly IHubContext<ChatterHub> _hubContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="SignalRChatNotifier"/> class.
        /// </summary>
        /// <param name="hubContext">The SignalR hub context for <see cref="ChatterHub"/>.</param>
        public SignalRChatNotifier(IHubContext<ChatterHub> hubContext)
        {
            _hubContext = hubContext;
        }

        /// <inheritdoc />
        public async Task NotifyConversationCreatedAsync(
            IEnumerable<Guid> userIds,
            ConversationResponse conversation,
            CancellationToken cancellationToken = default)
        {
            var groups = ToUserGroups(userIds);
            if (groups.Count == 0)
            {
                return;
            }

            await _hubContext.Clients.Groups(groups)
                .SendAsync("ConversationCreated", conversation, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyConversationUpdatedAsync(
            IEnumerable<Guid> userIds,
            ConversationResponse conversation,
            CancellationToken cancellationToken = default)
        {
            var groups = ToUserGroups(userIds);
            if (groups.Count == 0)
            {
                return;
            }

            await _hubContext.Clients.Groups(groups)
                .SendAsync("ConversationUpdated", conversation, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyConversationThemeUpdatedAsync(
            IEnumerable<Guid> participantIds,
            Guid conversationId,
            string themeColor,
            CancellationToken cancellationToken = default)
        {
            var groups = ToUserGroups(participantIds);
            if (groups.Count == 0)
            {
                return;
            }

            await _hubContext.Clients.Groups(groups)
                .SendAsync("ConversationThemeUpdated", conversationId, themeColor, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyConversationRemovedAsync(
            IEnumerable<Guid> userIds,
            Guid conversationId,
            CancellationToken cancellationToken = default)
        {
            var groups = ToUserGroups(userIds);
            if (groups.Count == 0)
            {
                return;
            }

            await _hubContext.Clients.Groups(groups)
                .SendAsync("ConversationRemoved", conversationId, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyMessageReceivedAsync(
            IEnumerable<Guid> participantIds,
            MessageResponse message,
            CancellationToken cancellationToken = default)
        {
            var groups = ToUserGroups(participantIds);
            if (groups.Count == 0)
            {
                return;
            }

            await _hubContext.Clients.Groups(groups)
                .SendAsync("ReceiveMessage", message, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyMessageDeletedAsync(
            IEnumerable<Guid> participantIds,
            Guid conversationId,
            Guid messageId,
            CancellationToken cancellationToken = default)
        {
            var groups = ToUserGroups(participantIds);
            if (groups.Count == 0)
            {
                return;
            }

            await _hubContext.Clients.Groups(groups)
                .SendAsync("MessageDeleted", conversationId, messageId, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyMessageReadAsync(
            Guid conversationId,
            Guid readerId,
            Guid messageId,
            DateTime readAt,
            CancellationToken cancellationToken = default)
        {
            // Broadcast to both the conversation group and the reader's personal group (multi-tab unread sync).
            var targets = new[]
            {
                ChatterHub.GetConversationGroup(conversationId),
                ChatterHub.GetUserGroup(readerId)
            };

            await _hubContext.Clients.Groups(targets)
                .SendAsync("MessageRead", conversationId, readerId, messageId, readAt, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyUserOfflineAsync(
            IEnumerable<Guid> friendIds,
            Guid userId,
            DateTime lastSeen,
            CancellationToken cancellationToken = default)
        {
            var groups = ToUserGroups(friendIds);
            if (groups.Count == 0)
            {
                return;
            }

            await _hubContext.Clients.Groups(groups)
                .SendAsync("UserOffline", userId, lastSeen, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyAiStreamStartAsync(
            Guid userId,
            Guid conversationId,
            Guid tempMessageId,
            Guid botUserId,
            CancellationToken cancellationToken = default)
        {
            await _hubContext.Clients.Group(ChatterHub.GetUserGroup(userId))
                .SendAsync("AiStreamStart", conversationId, tempMessageId, botUserId, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyAiChunkAsync(
            Guid userId,
            Guid conversationId,
            Guid tempMessageId,
            string chunk,
            CancellationToken cancellationToken = default)
        {
            await _hubContext.Clients.Group(ChatterHub.GetUserGroup(userId))
                .SendAsync("ReceiveAiChunk", conversationId, tempMessageId, chunk, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyAiStreamEndAsync(
            Guid userId,
            Guid conversationId,
            Guid tempMessageId,
            MessageResponse savedMessage,
            CancellationToken cancellationToken = default)
        {
            await _hubContext.Clients.Group(ChatterHub.GetUserGroup(userId))
                .SendAsync("AiStreamEnd", conversationId, tempMessageId, savedMessage, cancellationToken);
        }

        /// <inheritdoc />
        public async Task NotifyAiStreamErrorAsync(
            Guid userId,
            Guid conversationId,
            Guid tempMessageId,
            string errorMessage,
            CancellationToken cancellationToken = default)
        {
            await _hubContext.Clients.Group(ChatterHub.GetUserGroup(userId))
                .SendAsync("AiStreamError", conversationId, tempMessageId, errorMessage, cancellationToken);
        }

        private static List<string> ToUserGroups(IEnumerable<Guid> userIds)
        {
            return userIds
                .Distinct()
                .Select(ChatterHub.GetUserGroup)
                .ToList();
        }
    }
}
