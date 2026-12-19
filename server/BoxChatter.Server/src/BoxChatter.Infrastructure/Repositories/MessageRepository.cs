using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Repository implementation for <see cref="Message"/> queries and composite cursor pagination.
    /// </summary>
    public class MessageRepository : GenericRepository<Message>, IMessageRepository
    {
        private readonly AppDbContext _dbContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="MessageRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public MessageRepository(AppDbContext dbContext)
            : base(dbContext)
        {
            _dbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<CursorPagedResponse<MessageResponse>> GetConversationMessagesAsync(
            Guid conversationId,
            DateTime? cursorCreatedAt,
            Guid? cursorId,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var query = _dbContext.Messages
                .AsNoTracking()
                .Where(m => m.ConversationId == conversationId);

            if (cursorCreatedAt.HasValue && cursorId.HasValue)
            {
                var cursorTime = cursorCreatedAt.Value;
                var cursorMessageId = cursorId.Value;
                query = query.Where(m =>
                    m.CreatedAt < cursorTime ||
                    (m.CreatedAt == cursorTime && m.Id.CompareTo(cursorMessageId) < 0));
            }

            var rows = await ProjectMessages(
                    query.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id))
                .Take(limit + 1)
                .ToListAsync(cancellationToken);

            var hasMore = rows.Count > limit;
            var items = hasMore ? rows.Take(limit).ToList() : rows;
            var nextCursor = hasMore && items.Count > 0
                ? CursorHelper.Encode(items[^1].CreatedAt, items[^1].Id)
                : null;

            return new CursorPagedResponse<MessageResponse>
            {
                Items = items,
                NextCursor = nextCursor,
                HasMore = hasMore
            };
        }

        /// <inheritdoc />
        public async Task<MessageResponse?> GetMessageResponseByIdAsync(
            Guid messageId,
            CancellationToken cancellationToken = default)
        {
            return await ProjectMessages(
                    _dbContext.Messages.AsNoTracking().Where(m => m.Id == messageId))
                .FirstOrDefaultAsync(cancellationToken);
        }

        private static IQueryable<MessageResponse> ProjectMessages(IQueryable<Message> query)
        {
            return query.Select(m => new MessageResponse
            {
                Id = m.Id,
                ConversationId = m.ConversationId,
                Sender = new MessageSenderResponse
                {
                    Id = m.Sender.Id,
                    Username = m.Sender.Username,
                    FullName = m.Sender.FullName,
                    AvatarUrl = m.Sender.AvatarUrl,
                    IsBot = m.Sender.IsBot
                },
                Content = m.IsDeleted ? null : m.Content,
                MediaUrl = m.IsDeleted ? null : m.MediaUrl,
                MessageType = m.MessageType,
                IsDeleted = m.IsDeleted,
                DeletedAt = m.DeletedAt,
                CreatedAt = m.CreatedAt,
                ReplyToMessage = m.ReplyToMessage == null
                    ? null
                    : new ReplyMessageSummaryResponse
                    {
                        Id = m.ReplyToMessage.Id,
                        SenderId = m.ReplyToMessage.SenderId,
                        SenderName = m.ReplyToMessage.Sender.FullName,
                        Content = m.ReplyToMessage.IsDeleted ? null : m.ReplyToMessage.Content,
                        MediaUrl = m.ReplyToMessage.IsDeleted ? null : m.ReplyToMessage.MediaUrl,
                        MessageType = m.ReplyToMessage.MessageType,
                        IsDeleted = m.ReplyToMessage.IsDeleted
                    },
                Call = m.Call == null
                    ? null
                    : new CallMessageSummaryResponse
                    {
                        CallId = m.Call.Id,
                        CallerId = m.Call.CallerId,
                        CalleeId = m.Call.CalleeId,
                        Status = m.Call.Status,
                        EndReason = m.Call.EndReason,
                        DurationSeconds = m.Call.DurationSeconds
                    }
            });
        }
    }
}
