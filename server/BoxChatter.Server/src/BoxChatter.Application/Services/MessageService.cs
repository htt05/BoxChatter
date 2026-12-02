using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using Microsoft.Extensions.Logging;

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
            ILogger<MessageService> logger)
        {
            _messageRepository = messageRepository;
            _conversationRepository = conversationRepository;
            _friendshipRepository = friendshipRepository;
            _fileStorageService = fileStorageService;
            _chatNotifier = chatNotifier;
            _unitOfWork = unitOfWork;
            _logger = logger;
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
            if (request.MessageType == MessageType.System)
            {
                throw new AppException("System messages cannot be sent by users.", 400);
            }

            var conversation = await _conversationRepository.GetByIdWithParticipantsAsync(conversationId, cancellationToken)
                ?? throw new AppException("Conversation not found.", 404);

            var senderParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == currentUserId)
                ?? throw new AppException("You are not a participant of this conversation.", 403);

            if (conversation.Type == ConversationType.Direct)
            {
                var counterpart = conversation.Participants.FirstOrDefault(p => p.UserId != currentUserId);
                if (counterpart is not null)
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

            var normalizedContent = string.IsNullOrWhiteSpace(request.Content) ? null : request.Content.Trim();
            var normalizedMediaUrl = string.IsNullOrWhiteSpace(request.MediaUrl) ? null : request.MediaUrl.Trim();
            var normalizedPublicId = string.IsNullOrWhiteSpace(request.MediaPublicId) ? null : request.MediaPublicId.Trim();

            if (normalizedContent is null && normalizedMediaUrl is null)
            {
                throw new AppException("Message must contain text content or a media attachment.", 400);
            }

            if (request.MessageType != MessageType.Text || normalizedMediaUrl is not null)
            {
                MediaOwnershipHelper.ValidateChatMediaAsset(normalizedPublicId, normalizedMediaUrl, currentUserId);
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

            if (message.MessageType == MessageType.System)
            {
                throw new AppException("System messages cannot be recalled.", 400);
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
    }
}
