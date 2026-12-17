using System.Collections.Concurrent;
using System.Text;
using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Coordinates background AI response streaming, per-conversation concurrency locks, and persistence.
    /// </summary>
    public sealed class AiStreamCoordinator : IAiStreamCoordinator
    {
        private readonly ConcurrentDictionary<Guid, byte> _activeStreams = new();
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly AiSettings _settings;
        private readonly ILogger<AiStreamCoordinator> _logger;
        private readonly IWebPushService? _webPushService;

        /// <summary>
        /// Initializes a new instance of the <see cref="AiStreamCoordinator"/> class.
        /// </summary>
        /// <param name="scopeFactory">The service scope factory for background execution.</param>
        /// <param name="settings">The AI configuration settings.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="webPushService">Optional Web Push queue service.</param>
        public AiStreamCoordinator(
            IServiceScopeFactory scopeFactory,
            IOptions<AiSettings> settings,
            ILogger<AiStreamCoordinator> logger,
            IWebPushService? webPushService = null)
        {
            _scopeFactory = scopeFactory;
            _settings = settings.Value;
            _logger = logger;
            _webPushService = webPushService;
        }

        /// <inheritdoc />
        public bool IsStreaming(Guid conversationId)
        {
            return _activeStreams.ContainsKey(conversationId);
        }

        /// <inheritdoc />
        public void EnqueueReply(Guid conversationId, Guid triggeringUserId)
        {
            if (!_activeStreams.TryAdd(conversationId, 0))
            {
                return;
            }

            _ = Task.Run(() => ProcessReplyAsync(conversationId, triggeringUserId));
        }

        private async Task ProcessReplyAsync(Guid conversationId, Guid triggeringUserId)
        {
            var tempMessageId = UuidGenerator.NewUuidV7();

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var aiChatService = scope.ServiceProvider.GetRequiredService<IAiChatService>();
                var chatNotifier = scope.ServiceProvider.GetRequiredService<IChatNotifier>();
                var messageRepository = scope.ServiceProvider.GetRequiredService<IMessageRepository>();

                await chatNotifier.NotifyAiStreamStartAsync(
                    triggeringUserId,
                    conversationId,
                    tempMessageId,
                    _settings.BotUserId);

                var contextLimit = Math.Clamp(_settings.ContextMessageLimit, 1, 15);
                var recentMessages = await dbContext.Messages
                    .AsNoTracking()
                    .Where(m => m.ConversationId == conversationId
                        && !m.IsDeleted
                        && m.MessageType == MessageType.Text
                        && m.Content != null)
                    .OrderByDescending(m => m.CreatedAt)
                    .ThenByDescending(m => m.Id)
                    .Take(contextLimit)
                    .Select(m => new
                    {
                        m.SenderId,
                        m.Content,
                        ReplyContent = m.ReplyToMessage != null && !m.ReplyToMessage.IsDeleted
                            ? m.ReplyToMessage.Content
                            : null,
                        ReplySenderName = m.ReplyToMessage != null
                            ? m.ReplyToMessage.Sender.FullName
                            : null
                    })
                    .ToListAsync();

                recentMessages.Reverse();

                var history = recentMessages
                    .Select(m =>
                    {
                        var text = !string.IsNullOrWhiteSpace(m.ReplyContent)
                            ? $"[Đang trả lời tin nhắn của {m.ReplySenderName ?? "người dùng"}: \"{m.ReplyContent}\"]\n{m.Content}"
                            : m.Content!;
                        return new AiChatTurn(
                            m.SenderId == _settings.BotUserId ? "model" : "user",
                            text);
                    })
                    .ToList();

                var fullReply = new StringBuilder();

                await foreach (var chunk in aiChatService.StreamReplyAsync(_settings.SystemPrompt, history))
                {
                    if (string.IsNullOrEmpty(chunk))
                    {
                        continue;
                    }

                    fullReply.Append(chunk);
                    await chatNotifier.NotifyAiChunkAsync(
                        triggeringUserId,
                        conversationId,
                        tempMessageId,
                        chunk);
                }

                var finalContent = fullReply.ToString().Trim();
                if (string.IsNullOrEmpty(finalContent))
                {
                    await chatNotifier.NotifyAiStreamErrorAsync(
                        triggeringUserId,
                        conversationId,
                        tempMessageId,
                        "Trợ lý AI hiện đang quá tải, vui lòng thử lại sau.");
                    return;
                }

                var now = DateTime.UtcNow;
                var botMessage = new Message
                {
                    Id = UuidGenerator.NewUuidV7(),
                    ConversationId = conversationId,
                    SenderId = _settings.BotUserId,
                    Content = finalContent,
                    MessageType = MessageType.Text,
                    IsDeleted = false,
                    CreatedAt = now
                };

                await dbContext.Messages.AddAsync(botMessage);

                var conversation = await dbContext.Conversations
                    .FirstOrDefaultAsync(c => c.Id == conversationId);

                if (conversation is not null)
                {
                    conversation.LastMessageId = botMessage.Id;
                    conversation.UpdatedAt = now;
                }

                await dbContext.SaveChangesAsync();

                var savedResponse = await messageRepository.GetMessageResponseByIdAsync(botMessage.Id);
                if (savedResponse is not null)
                {
                    await chatNotifier.NotifyAiStreamEndAsync(
                        triggeringUserId,
                        conversationId,
                        tempMessageId,
                        savedResponse);

                    _webPushService?.EnqueueMessagePush(new PushDispatchWorkItem(
                        [triggeringUserId],
                        conversationId,
                        string.IsNullOrWhiteSpace(savedResponse.Sender.FullName) ? "BoxChatter AI" : savedResponse.Sender.FullName,
                        PushPayloadHelper.FormatMessagePreview(savedResponse.MessageType, savedResponse.Content),
                        savedResponse.Sender.AvatarUrl));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while streaming AI response for conversation {ConversationId}.",
                    conversationId);

                try
                {
                    using var errorScope = _scopeFactory.CreateScope();
                    var chatNotifier = errorScope.ServiceProvider.GetRequiredService<IChatNotifier>();
                    await chatNotifier.NotifyAiStreamErrorAsync(
                        triggeringUserId,
                        conversationId,
                        tempMessageId,
                        "Trợ lý AI hiện đang quá tải, vui lòng thử lại sau.");
                }
                catch (Exception notifyEx)
                {
                    _logger.LogError(notifyEx, "Failed to notify client of AI stream error.");
                }
            }
            finally
            {
                _activeStreams.TryRemove(conversationId, out _);
            }
        }
    }
}
