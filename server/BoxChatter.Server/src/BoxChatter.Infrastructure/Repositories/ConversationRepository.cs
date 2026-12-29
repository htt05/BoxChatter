using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Repository implementation for <see cref="Conversation"/> and <see cref="ConversationParticipant"/> queries.
    /// </summary>
    public class ConversationRepository : GenericRepository<Conversation>, IConversationRepository
    {
        private readonly AppDbContext _dbContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="ConversationRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public ConversationRepository(AppDbContext dbContext)
            : base(dbContext)
        {
            _dbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ConversationResponse>> GetUserConversationsAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            var conversations = await _dbContext.Conversations
                .AsNoTracking()
                .Where(c => c.Participants.Any(p => p.UserId == userId))
                .OrderByDescending(c => c.UpdatedAt)
                .ThenByDescending(c => c.Id)
                .Select(c => new ConversationProjection
                {
                    Id = c.Id,
                    Type = c.Type,
                    Name = c.Name,
                    AvatarUrl = c.AvatarUrl,
                    ThemeColor = c.ThemeColor,
                    UpdatedAt = c.UpdatedAt,
                    LastMessage = c.LastMessage == null
                        ? null
                        : new MessageSummaryResponse
                        {
                            Id = c.LastMessage.Id,
                            SenderId = c.LastMessage.SenderId,
                            SenderName = c.LastMessage.Sender.FullName,
                            Content = c.LastMessage.IsDeleted ? null : c.LastMessage.Content,
                            MessageType = c.LastMessage.MessageType,
                            IsDeleted = c.LastMessage.IsDeleted,
                            CreatedAt = c.LastMessage.CreatedAt
                        },
                    Participants = c.Participants
                        .OrderBy(p => p.JoinedAt)
                        .Select(p => new ConversationParticipantResponse
                        {
                            UserId = p.UserId,
                            Username = p.User.Username,
                            FullName = p.User.FullName,
                            AvatarUrl = p.User.AvatarUrl,
                            Role = p.Role,
                            IsOnline = p.User.IsOnline || p.User.IsBot,
                            IsBot = p.User.IsBot,
                            LastSeen = p.User.LastSeen,
                            JoinedAt = p.JoinedAt,
                            LastReadMessageId = p.LastReadMessageId,
                            LastReadAt = p.LastReadAt
                        })
                        .ToList()
                })
                .ToListAsync(cancellationToken);

            if (conversations.Count == 0)
            {
                return Array.Empty<ConversationResponse>();
            }

            var conversationIds = conversations.Select(c => c.Id).ToList();
            var unreadMap = await GetUnreadCountsAsync(userId, conversationIds, cancellationToken);
            foreach (var conv in conversations)
            {
                conv.UnreadCount = unreadMap.GetValueOrDefault(conv.Id, 0);
            }

            return conversations.Select(c => MapToResponse(c, userId)).ToList();
        }

        /// <inheritdoc />
        public async Task<ConversationResponse?> GetConversationResponseByIdAsync(
            Guid conversationId,
            Guid viewerId,
            CancellationToken cancellationToken = default)
        {
            var projection = await _dbContext.Conversations
                .AsNoTracking()
                .Where(c => c.Id == conversationId && c.Participants.Any(p => p.UserId == viewerId))
                .Select(c => new ConversationProjection
                {
                    Id = c.Id,
                    Type = c.Type,
                    Name = c.Name,
                    AvatarUrl = c.AvatarUrl,
                    ThemeColor = c.ThemeColor,
                    UpdatedAt = c.UpdatedAt,
                    LastMessage = c.LastMessage == null
                        ? null
                        : new MessageSummaryResponse
                        {
                            Id = c.LastMessage.Id,
                            SenderId = c.LastMessage.SenderId,
                            SenderName = c.LastMessage.Sender.FullName,
                            Content = c.LastMessage.IsDeleted ? null : c.LastMessage.Content,
                            MessageType = c.LastMessage.MessageType,
                            IsDeleted = c.LastMessage.IsDeleted,
                            CreatedAt = c.LastMessage.CreatedAt
                        },
                    Participants = c.Participants
                        .OrderBy(p => p.JoinedAt)
                        .Select(p => new ConversationParticipantResponse
                        {
                            UserId = p.UserId,
                            Username = p.User.Username,
                            FullName = p.User.FullName,
                            AvatarUrl = p.User.AvatarUrl,
                            Role = p.Role,
                            IsOnline = p.User.IsOnline || p.User.IsBot,
                            IsBot = p.User.IsBot,
                            LastSeen = p.User.LastSeen,
                            JoinedAt = p.JoinedAt,
                            LastReadMessageId = p.LastReadMessageId,
                            LastReadAt = p.LastReadAt
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (projection is null)
            {
                return null;
            }

            var viewerLastReadAt = projection.Participants
                .FirstOrDefault(p => p.UserId == viewerId)?.LastReadAt;
            projection.UnreadCount = await _dbContext.Messages
                .AsNoTracking()
                .CountAsync(
                    m => m.ConversationId == conversationId
                        && m.SenderId != viewerId
                        && (viewerLastReadAt == null || m.CreatedAt > viewerLastReadAt.Value),
                    cancellationToken);

            return MapToResponse(projection, viewerId);
        }

        private async Task<Dictionary<Guid, int>> GetUnreadCountsAsync(
            Guid userId,
            List<Guid> conversationIds,
            CancellationToken cancellationToken)
        {
            var rows = await _dbContext.Messages
                .AsNoTracking()
                .Where(m => conversationIds.Contains(m.ConversationId) && m.SenderId != userId)
                .Join(
                    _dbContext.ConversationParticipants
                        .AsNoTracking()
                        .Where(p => p.UserId == userId && conversationIds.Contains(p.ConversationId)),
                    m => m.ConversationId,
                    p => p.ConversationId,
                    (m, p) => new { m.ConversationId, m.CreatedAt, p.LastReadAt })
                .Where(x => x.LastReadAt == null || x.CreatedAt > x.LastReadAt.Value)
                .GroupBy(x => x.ConversationId)
                .Select(g => new { ConversationId = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            return rows.ToDictionary(r => r.ConversationId, r => r.Count);
        }

        /// <inheritdoc />
        public async Task<Conversation?> GetDirectConversationAsync(
            Guid userAId,
            Guid userBId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Conversations
                .Include(c => c.Participants)
                .FirstOrDefaultAsync(
                    c => c.Type == ConversationType.Direct
                        && c.Participants.Count == 2
                        && c.Participants.Any(p => p.UserId == userAId)
                        && c.Participants.Any(p => p.UserId == userBId),
                    cancellationToken);
        }

        /// <inheritdoc />
        public async Task<Conversation?> GetByIdWithParticipantsAsync(
            Guid conversationId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Conversations
                .Include(c => c.Participants)
                .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Guid>> GetUserConversationIdsAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.ConversationParticipants
                .AsNoTracking()
                .Where(cp => cp.UserId == userId)
                .Select(cp => cp.ConversationId)
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<ConversationParticipant?> GetParticipantAsync(
            Guid conversationId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.ConversationParticipants
                .FirstOrDefaultAsync(
                    cp => cp.ConversationId == conversationId && cp.UserId == userId,
                    cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Guid>> GetParticipantUserIdsAsync(
            Guid conversationId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.ConversationParticipants
                .AsNoTracking()
                .Where(cp => cp.ConversationId == conversationId)
                .Select(cp => cp.UserId)
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task AddParticipantAsync(
            ConversationParticipant participant,
            CancellationToken cancellationToken = default)
        {
            await _dbContext.ConversationParticipants.AddAsync(participant, cancellationToken);
        }

        /// <inheritdoc />
        public void RemoveParticipant(ConversationParticipant participant)
        {
            _dbContext.ConversationParticipants.Remove(participant);
        }

        /// <inheritdoc />
        public async Task DeleteConversationWithMessagesAsync(
            Conversation conversation,
            CancellationToken cancellationToken = default)
        {
            // Break circular FK references before deleting messages and conversation.
            conversation.LastMessageId = null;
            var participants = await _dbContext.ConversationParticipants
                .Where(cp => cp.ConversationId == conversation.Id)
                .ToListAsync(cancellationToken);
            foreach (var participant in participants)
            {
                participant.LastReadMessageId = null;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            var messages = await _dbContext.Messages
                .IgnoreQueryFilters()
                .Where(m => m.ConversationId == conversation.Id)
                .ToListAsync(cancellationToken);
            if (messages.Count > 0)
            {
                _dbContext.Messages.RemoveRange(messages);
            }

            _dbContext.Conversations.Remove(conversation);
        }

        private static ConversationResponse MapToResponse(ConversationProjection projection, Guid viewerId)
        {
            var counterpart = projection.Type == ConversationType.Direct
                ? projection.Participants.FirstOrDefault(p => p.UserId != viewerId)
                : null;

            return new ConversationResponse
            {
                Id = projection.Id,
                Type = projection.Type,
                Name = projection.Name,
                AvatarUrl = projection.AvatarUrl,
                ThemeColor = projection.ThemeColor,
                DisplayName = projection.Type == ConversationType.Direct
                    ? counterpart?.FullName ?? "Người dùng BoxChatter"
                    : projection.Name ?? "Nhóm chat",
                DisplayAvatar = projection.Type == ConversationType.Direct
                    ? counterpart?.AvatarUrl
                    : projection.AvatarUrl,
                IsOnline = projection.Type == ConversationType.Direct && ((counterpart?.IsOnline ?? false) || (counterpart?.IsBot ?? false)),
                IsBot = projection.Type == ConversationType.Direct && (counterpart?.IsBot ?? false),
                LastSeen = projection.Type == ConversationType.Direct ? counterpart?.LastSeen : null,
                UnreadCount = projection.UnreadCount,
                UpdatedAt = projection.UpdatedAt,
                LastMessage = projection.LastMessage,
                Participants = projection.Participants
            };
        }

        private sealed class ConversationProjection
        {
            public Guid Id { get; set; }
            public ConversationType Type { get; set; }
            public string? Name { get; set; }
            public string? AvatarUrl { get; set; }
            public string? ThemeColor { get; set; }
            public DateTime UpdatedAt { get; set; }
            public MessageSummaryResponse? LastMessage { get; set; }
            public List<ConversationParticipantResponse> Participants { get; set; } = new();
            public int UnreadCount { get; set; }
        }
    }
}
