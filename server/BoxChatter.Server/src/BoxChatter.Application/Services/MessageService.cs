using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BoxChatter.Application.Services
{
    /// <summary>
    /// Implements chat message retrieval, sending, and recall with real-time broadcasting.
    /// </summary>
    public class MessageService : IMessageService
    {
        private const int DefaultPageSize = 25;
        private const int MaxPageSize = 50;

        private readonly IMessageRepository _messageRepository;
        private readonly IConversationRepository _conversationRepository;
        private readonly IFriendshipRepository _friendshipRepository;
        private readonly IFileStorageService _fileStorageService;
        private readonly IChatNotifier _chatNotifier;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<MessageService> _logger;
        private readonly IAiRateLimitService? _aiRateLimitService;
        private readonly IAiStreamCoordinator? _aiStreamCoordinator;
        private readonly IWebPushService? _webPushService;
        private readonly AiSettings _aiSettings;

        /// <summary>
        /// Initializes a new instance of the <see cref="MessageService"/> class.
        /// </summary>
        public MessageService(
            IMessageRepository messageRepository,
            IConversationRepository conversationRepository,
            IFriendshipRepository friendshipRepository,
            IFileStorageService fileStorageService,
            IChatNotifier chatNotifier,
            IUnitOfWork unitOfWork,
            ILogger<MessageService> logger,
            IAiRateLimitService? aiRateLimitService = null,
            IAiStreamCoordinator? aiStreamCoordinator = null,
            IOptions<AiSettings>? aiSettings = null,
            IWebPushService? webPushService = null)
        {
            _messageRepository = messageRepository;
            _conversationRepository = conversationRepository;
            _friendshipRepository = friendshipRepository;
            _fileStorageService = fileStorageService;
            _chatNotifier = chatNotifier;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _aiRateLimitService = aiRateLimitService;
            _aiStreamCoordinator = aiStreamCoordinator;
            _aiSettings = aiSettings?.Value ?? new AiSettings();
            _webPushService = webPushService;
        }

        /// <inheritdoc />
        public async Task<CursorPagedResponse<MessageResponse>> GetMessagesAsync(
            Guid currentUserId,
            Guid conversationId,
            string? cursor,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
            if (conversation is null)
            {
                throw new AppException("Conversation not found.", 404);
            }

            var participant = await _conversationRepository.GetParticipantAsync(conversationId, currentUserId, cancellationToken);
            if (participant is null)
            {
                throw new AppException("You do not have permission to view messages in this conversation.", 403);
            }

            var normalizedLimit = limit <= 0 ? DefaultPageSize : Math.Min(limit, MaxPageSize);
            DateTime? cursorCreatedAt = null;
            Guid? cursorId = null;

            if (!string.IsNullOrWhiteSpace(cursor))
            {
                var decoded = CursorHelper.Decode(cursor);
                cursorCreatedAt = decoded.CreatedAtUtc;
                cursorId = decoded.Id;
            }

            return await _messageRepository.GetConversationMessagesAsync(
                conversationId,
                cursorCreatedAt,
                cursorId,
                normalizedLimit,
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task<MessageResponse> SendMessageAsync(
            Guid currentUserId,
            Guid conversationId,
            SendMessageRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request.MessageType == MessageType.System || request.MessageType == MessageType.Call)
            {
                throw new AppException("System and call messages cannot be sent by users.", 400);
            }

            var conversation = await _conversationRepository.GetByIdWithParticipantsAsync(conversationId, cancellationToken)
                ?? throw new AppException("Conversation not found.", 404);

            var senderParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == currentUserId)
                ?? throw new AppException("You are not a participant of this conversation.", 403);

            var isBotDirectConversation = false;
            if (conversation.Type == ConversationType.Direct)
            {
                var counterpart = conversation.Participants.FirstOrDefault(p => p.UserId != currentUserId);
                if (counterpart is not null)
                {
                    isBotDirectConversation = counterpart.User?.IsBot == true || counterpart.UserId == _aiSettings.BotUserId;

                    if (!isBotDirectConversation)
                    {
                        var friendship = await _friendshipRepository.GetBetweenUsersAsync(
                            currentUserId,
                            counterpart.UserId,
                            cancellationToken);

                        if (friendship is not null && friendship.Status == FriendshipStatus.Blocked)
                        {
                            throw new AppException("Cannot send message due to a block relationship.", 403);
                        }
                    }
                }
            }

            var normalizedContent = string.IsNullOrWhiteSpace(request.Content) ? null : request.Content.Trim();
            var normalizedMediaUrl = string.IsNullOrWhiteSpace(request.MediaUrl) ? null : request.MediaUrl.Trim();
            var normalizedPublicId = string.IsNullOrWhiteSpace(request.MediaPublicId) ? null : request.MediaPublicId.Trim();

            if (normalizedContent is null && normalizedMediaUrl is null)
            {
                throw new AppException("Message must contain text content or a media attachment.", 400);
            }

            if (isBotDirectConversation)
            {
                if (!_aiSettings.Enabled)
                {
                    throw new AppException("Trợ lý AI hiện đang tạm ngưng hoạt động.", 503);
                }

                if (request.MessageType != MessageType.Text || normalizedMediaUrl is not null || normalizedContent is null)
                {
                    throw new AppException("Trợ lý AI hiện chỉ hỗ trợ tin nhắn văn bản.", 400);
                }

                if (normalizedContent.Length > _aiSettings.MaxInputLength)
                {
                    throw new AppException($"Tin nhắn gửi trợ lý AI không được vượt quá {_aiSettings.MaxInputLength} ký tự.", 400);
                }

                if (_aiStreamCoordinator?.IsStreaming(conversationId) == true)
                {
                    throw new AppException("Trợ lý AI đang trả lời, vui lòng chờ giây lát.", 409);
                }

                if (_aiRateLimitService is not null && !_aiRateLimitService.TryConsumeQuota(currentUserId))
                {
                    throw new AppException("Bạn đang gửi quá nhanh, vui lòng thử lại sau ít phút.", 429);
                }
            }

            if (request.MessageType != MessageType.Text || normalizedMediaUrl is not null)
            {
                MediaOwnershipHelper.ValidateChatMediaAsset(normalizedPublicId, normalizedMediaUrl, currentUserId);
            }

            Guid? validatedReplyToMessageId = null;
            if (request.ReplyToMessageId.HasValue)
            {
                var replyTarget = await _messageRepository.GetByIdAsync(request.ReplyToMessageId.Value, cancellationToken)
                    ?? throw new AppException("Replied message not found.", 404);

                if (replyTarget.ConversationId != conversationId)
                {
                    throw new AppException("Cannot reply to a message from another conversation.", 400);
                }

                if (replyTarget.MessageType == MessageType.System || replyTarget.MessageType == MessageType.Call)
                {
                    throw new AppException("System and call messages cannot be replied to.", 400);
                }

                if (replyTarget.IsDeleted)
                {
                    throw new AppException("Cannot reply to a recalled message.", 400);
                }

                validatedReplyToMessageId = replyTarget.Id;
            }

            var now = DateTime.UtcNow;
            var message = new Message
            {
                Id = UuidGenerator.NewUuidV7(),
                ConversationId = conversationId,
                SenderId = currentUserId,
                Content = normalizedContent,
                MediaUrl = normalizedMediaUrl,
                MediaPublicId = normalizedPublicId,
                MessageType = request.MessageType,
                ReplyToMessageId = validatedReplyToMessageId,
                IsDeleted = false,
                CreatedAt = now
            };

            await _messageRepository.AddAsync(message, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            conversation.LastMessageId = message.Id;
            conversation.UpdatedAt = now;
            senderParticipant.LastReadMessageId = message.Id;
            senderParticipant.LastReadAt = now;
            _conversationRepository.Update(conversation);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var response = await _messageRepository.GetMessageResponseByIdAsync(message.Id, cancellationToken)
                ?? throw new AppException("Failed to load created message.", 500);

            var participantIds = conversation.Participants.Select(p => p.UserId).ToList();
            await _chatNotifier.NotifyMessageReceivedAsync(participantIds, response, cancellationToken);

            EnqueueWebPushIfNeeded(conversation, currentUserId, response);

            if (isBotDirectConversation)
            {
                _aiStreamCoordinator?.EnqueueReply(conversationId, currentUserId);
            }

            return response;
        }

        /// <inheritdoc />
        public async Task DeleteMessageAsync(
            Guid currentUserId,
            Guid messageId,
            CancellationToken cancellationToken = default)
        {
            var message = await _messageRepository.GetByIdAsync(messageId, cancellationToken)
                ?? throw new AppException("Message not found.", 404);

            if (message.SenderId != currentUserId)
            {
                throw new AppException("You do not have permission to recall this message.", 403);
            }

            if (message.MessageType == MessageType.System || message.MessageType == MessageType.Call)
            {
                throw new AppException("System and call messages cannot be recalled.", 400);
            }

            if (message.IsDeleted)
            {
                return;
            }

            var publicIdToDelete = message.MediaPublicId;

            message.IsDeleted = true;
            message.DeletedAt = DateTime.UtcNow;
            message.Content = null;
            message.MediaUrl = null;
            message.MediaPublicId = null;

            _messageRepository.Update(message);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(publicIdToDelete)
                && MediaOwnershipHelper.IsAssetOwnedByUser(publicIdToDelete, currentUserId))
            {
                try
                {
                    await _fileStorageService.DeleteAsync(publicIdToDelete, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete recalled message media asset {PublicId}.", publicIdToDelete);
                }
            }

            var participantIds = await _conversationRepository.GetParticipantUserIdsAsync(
                message.ConversationId,
                cancellationToken);

            await _chatNotifier.NotifyMessageDeletedAsync(
                participantIds,
                message.ConversationId,
                message.Id,
                cancellationToken);
        }

        private void EnqueueWebPushIfNeeded(
            Conversation conversation,
            Guid senderId,
            MessageResponse response)
        {
            if (_webPushService is null || response.MessageType == MessageType.System)
            {
                return;
            }

            var recipientIds = conversation.Participants
                .Where(p => p.UserId != senderId
                    && p.UserId != _aiSettings.BotUserId
                    && p.User?.IsBot != true)
                .Select(p => p.UserId)
                .Distinct()
                .ToList();

            if (recipientIds.Count == 0)
            {
                return;
            }

            var senderName = string.IsNullOrWhiteSpace(response.Sender.FullName)
                ? response.Sender.Username
                : response.Sender.FullName;

            var title = conversation.Type == ConversationType.Group
                ? $"{senderName} trong {(string.IsNullOrWhiteSpace(conversation.Name) ? "Nhóm chat" : conversation.Name.Trim())}"
                : senderName;

            var body = PushPayloadHelper.FormatMessagePreview(response.MessageType, response.Content);
            var iconUrl = conversation.Type == ConversationType.Group
                ? conversation.AvatarUrl ?? response.Sender.AvatarUrl
                : response.Sender.AvatarUrl;

            _webPushService.EnqueueMessagePush(new PushDispatchWorkItem(
                recipientIds,
                conversation.Id,
                title,
                body,
                iconUrl));
        }
    }
}
