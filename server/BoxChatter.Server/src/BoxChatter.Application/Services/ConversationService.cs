using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using Mapster;
using Microsoft.Extensions.Options;

namespace BoxChatter.Application.Services
{
    /// <summary>
    /// Implements direct and group conversation lifecycle, participant management, and read receipts.
    /// </summary>
    public class ConversationService : IConversationService
    {
        private readonly IConversationRepository _conversationRepository;
        private readonly IMessageRepository _messageRepository;
        private readonly IUserRepository _userRepository;
        private readonly IFriendshipRepository _friendshipRepository;
        private readonly IPresenceTracker _presenceTracker;
        private readonly IChatNotifier _chatNotifier;
        private readonly IUnitOfWork _unitOfWork;
        private readonly AiSettings _aiSettings;

        /// <summary>
        /// Initializes a new instance of the <see cref="ConversationService"/> class.
        /// </summary>
        public ConversationService(
            IConversationRepository conversationRepository,
            IMessageRepository messageRepository,
            IUserRepository userRepository,
            IFriendshipRepository friendshipRepository,
            IPresenceTracker presenceTracker,
            IChatNotifier chatNotifier,
            IUnitOfWork unitOfWork,
            IOptions<AiSettings>? aiSettings = null)
        {
            _conversationRepository = conversationRepository;
            _messageRepository = messageRepository;
            _userRepository = userRepository;
            _friendshipRepository = friendshipRepository;
            _presenceTracker = presenceTracker;
            _chatNotifier = chatNotifier;
            _unitOfWork = unitOfWork;
            _aiSettings = aiSettings?.Value ?? new AiSettings();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ConversationResponse>> GetConversationsAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            var conversations = await _conversationRepository.GetUserConversationsAsync(currentUserId, cancellationToken);
            await EnrichConversationsAsync(conversations, currentUserId, cancellationToken);
            return conversations;
        }

        /// <inheritdoc />
        public async Task<ConversationResponse> GetConversationByIdAsync(
            Guid currentUserId,
            Guid conversationId,
            CancellationToken cancellationToken = default)
        {
            var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
            if (conversation is null)
            {
                throw new AppException("Conversation not found.", 404);
            }

            var response = await _conversationRepository.GetConversationResponseByIdAsync(
                conversationId,
                currentUserId,
                cancellationToken);

            if (response is null)
            {
                throw new AppException("You do not have permission to access this conversation.", 403);
            }

            await EnrichConversationsAsync([response], currentUserId, cancellationToken);
            return response;
        }

        /// <inheritdoc />
        public async Task<(ConversationResponse Conversation, bool IsCreated)> GetOrCreateDirectConversationAsync(
            Guid currentUserId,
            Guid targetUserId,
            CancellationToken cancellationToken = default)
        {
            if (currentUserId == targetUserId)
            {
                throw new AppException("You cannot start a direct conversation with yourself.", 400);
            }

            var targetUser = await _userRepository.GetByIdAsync(targetUserId, cancellationToken);
            if (targetUser is null)
            {
                throw new AppException("Target user not found.", 404);
            }

            var friendship = await _friendshipRepository.GetBetweenUsersAsync(currentUserId, targetUserId, cancellationToken);
            if (friendship is not null && friendship.Status == FriendshipStatus.Blocked)
            {
                throw new AppException("Cannot start a conversation due to a block relationship.", 403);
            }

            var existing = await _conversationRepository.GetDirectConversationAsync(
                currentUserId,
                targetUserId,
                cancellationToken);

            if (existing is not null)
            {
                var existingDto = await LoadConversationForUserAsync(existing.Id, currentUserId, cancellationToken);
                return (existingDto, false);
            }

            var now = DateTime.UtcNow;
            var conversation = new Conversation
            {
                Id = UuidGenerator.NewUuidV7(),
                Type = ConversationType.Direct,
                CreatedAt = now,
                UpdatedAt = now,
                Participants =
                {
                    new ConversationParticipant
                    {
                        UserId = currentUserId,
                        Role = ParticipantRole.Member,
                        JoinedAt = now
                    },
                    new ConversationParticipant
                    {
                        UserId = targetUserId,
                        Role = ParticipantRole.Member,
                        JoinedAt = now
                    }
                }
            };

            await _conversationRepository.AddAsync(conversation, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var currentDto = await LoadConversationForUserAsync(conversation.Id, currentUserId, cancellationToken);
            var targetDto = await LoadConversationForUserAsync(conversation.Id, targetUserId, cancellationToken);

            await _chatNotifier.NotifyConversationCreatedAsync([currentUserId], currentDto, cancellationToken);
            await _chatNotifier.NotifyConversationCreatedAsync([targetUserId], targetDto, cancellationToken);

            return (currentDto, true);
        }

        /// <inheritdoc />
        public async Task<ConversationResponse> CreateGroupConversationAsync(
            Guid currentUserId,
            CreateGroupConversationRequest request,
            CancellationToken cancellationToken = default)
        {
            var trimmedName = request.Name?.Trim() ?? string.Empty;
            if (trimmedName.Length is < 2 or > 100)
            {
                throw new AppException("Group name must be between 2 and 100 characters.", 400);
            }

            var otherParticipantIds = (request.ParticipantIds ?? new List<Guid>())
                .Where(id => id != Guid.Empty && id != currentUserId)
                .Distinct()
                .ToList();

            if (otherParticipantIds.Count < 2)
            {
                throw new AppException("A group conversation requires at least 2 other participants.", 400);
            }

            if (!string.IsNullOrWhiteSpace(request.AvatarUrl) || !string.IsNullOrWhiteSpace(request.AvatarPublicId))
            {
                MediaOwnershipHelper.ValidateChatMediaAsset(request.AvatarPublicId?.Trim(), request.AvatarUrl?.Trim(), currentUserId);
            }

            var creator = await _userRepository.GetByIdAsync(currentUserId, cancellationToken)
                ?? throw new AppException("Authenticated user not found.", 401);

            var targetUsers = await _userRepository.GetByIdsAsync(otherParticipantIds, cancellationToken);
            if (targetUsers.Count != otherParticipantIds.Count)
            {
                throw new AppException("One or more selected participants were not found.", 404);
            }

            await EnsureNoBlockedUsersAsync(currentUserId, otherParticipantIds, cancellationToken);

            var now = DateTime.UtcNow;
            var conversationId = UuidGenerator.NewUuidV7();
            var systemMessageId = UuidGenerator.NewUuidV7();

            var conversation = new Conversation
            {
                Id = conversationId,
                Type = ConversationType.Group,
                Name = trimmedName,
                AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim(),
                CreatedAt = now,
                UpdatedAt = now
            };

            conversation.Participants.Add(new ConversationParticipant
            {
                ConversationId = conversationId,
                UserId = currentUserId,
                Role = ParticipantRole.Admin,
                JoinedAt = now,
                LastReadMessageId = systemMessageId,
                LastReadAt = now
            });

            foreach (var participantId in otherParticipantIds)
            {
                conversation.Participants.Add(new ConversationParticipant
                {
                    ConversationId = conversationId,
                    UserId = participantId,
                    Role = ParticipantRole.Member,
                    JoinedAt = now
                });
            }

            var systemMessage = new Message
            {
                Id = systemMessageId,
                ConversationId = conversationId,
                SenderId = currentUserId,
                Content = $"{creator.FullName} đã tạo nhóm",
                MessageType = MessageType.System,
                CreatedAt = now
            };

            await _conversationRepository.AddAsync(conversation, cancellationToken);
            await _messageRepository.AddAsync(systemMessage, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            conversation.LastMessageId = systemMessageId;
            _conversationRepository.Update(conversation);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var creatorDto = await LoadConversationForUserAsync(conversationId, currentUserId, cancellationToken);
            foreach (var memberId in otherParticipantIds.Append(currentUserId))
            {
                var memberDto = memberId == currentUserId
                    ? creatorDto
                    : await LoadConversationForUserAsync(conversationId, memberId, cancellationToken);
                await _chatNotifier.NotifyConversationCreatedAsync([memberId], memberDto, cancellationToken);
            }

            return creatorDto;
        }

        /// <inheritdoc />
        public async Task<ConversationResponse> UpdateGroupConversationAsync(
            Guid currentUserId,
            Guid conversationId,
            UpdateGroupConversationRequest request,
            CancellationToken cancellationToken = default)
        {
            var conversation = await _conversationRepository.GetByIdWithParticipantsAsync(conversationId, cancellationToken)
                ?? throw new AppException("Conversation not found.", 404);

            if (conversation.Type != ConversationType.Group)
            {
                throw new AppException("Only group conversations can be updated.", 400);
            }

            var caller = conversation.Participants.FirstOrDefault(p => p.UserId == currentUserId)
                ?? throw new AppException("You are not a participant of this conversation.", 403);

            if (caller.Role != ParticipantRole.Admin)
            {
                throw new AppException("Only group admins can update group settings.", 403);
            }

            var trimmedName = request.Name?.Trim() ?? string.Empty;
            if (trimmedName.Length is < 2 or > 100)
            {
                throw new AppException("Group name must be between 2 and 100 characters.", 400);
            }

            if (!string.IsNullOrWhiteSpace(request.AvatarPublicId) || !string.IsNullOrWhiteSpace(request.AvatarUrl))
            {
                if (!string.Equals(request.AvatarUrl?.Trim(), conversation.AvatarUrl, StringComparison.Ordinal))
                {
                    MediaOwnershipHelper.ValidateChatMediaAsset(
                        request.AvatarPublicId?.Trim(),
                        request.AvatarUrl?.Trim(),
                        currentUserId);
                    conversation.AvatarUrl = request.AvatarUrl?.Trim();
                }
            }

            var now = DateTime.UtcNow;
            conversation.Name = trimmedName;
            conversation.UpdatedAt = now;

            var systemMessage = new Message
            {
                Id = UuidGenerator.NewUuidV7(),
                ConversationId = conversation.Id,
                SenderId = currentUserId,
                Content = $"{caller.User.FullName} đã đổi tên nhóm thành \"{trimmedName}\"",
                MessageType = MessageType.System,
                CreatedAt = now
            };

            await _messageRepository.AddAsync(systemMessage, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            conversation.LastMessageId = systemMessage.Id;
            caller.LastReadMessageId = systemMessage.Id;
            caller.LastReadAt = now;
            _conversationRepository.Update(conversation);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var participantIds = conversation.Participants.Select(p => p.UserId).ToList();
            var messageDto = await _messageRepository.GetMessageResponseByIdAsync(systemMessage.Id, cancellationToken);
            if (messageDto is not null)
            {
                await _chatNotifier.NotifyMessageReceivedAsync(participantIds, messageDto, cancellationToken);
            }

            var updatedDto = await LoadConversationForUserAsync(conversationId, currentUserId, cancellationToken);
            await NotifyConversationUpdatedPerMemberAsync(conversationId, participantIds, currentUserId, updatedDto, cancellationToken);

            return updatedDto;
        }

        /// <inheritdoc />
        public async Task<ConversationResponse> AddParticipantsAsync(
            Guid currentUserId,
            Guid conversationId,
            AddParticipantsRequest request,
            CancellationToken cancellationToken = default)
        {
            var conversation = await _conversationRepository.GetByIdWithParticipantsAsync(conversationId, cancellationToken)
                ?? throw new AppException("Conversation not found.", 404);

            if (conversation.Type != ConversationType.Group)
            {
                throw new AppException("Participants can only be added to group conversations.", 400);
            }

            var caller = conversation.Participants.FirstOrDefault(p => p.UserId == currentUserId)
                ?? throw new AppException("You are not a participant of this conversation.", 403);

            if (caller.Role != ParticipantRole.Admin)
            {
                throw new AppException("Only group admins can add participants.", 403);
            }

            var existingIds = conversation.Participants.Select(p => p.UserId).ToHashSet();
            var candidateIds = (request.UserIds ?? new List<Guid>())
                .Where(id => id != Guid.Empty && !existingIds.Contains(id))
                .Distinct()
                .ToList();

            if (candidateIds.Count == 0)
            {
                throw new AppException("No new valid participants were provided.", 400);
            }

            var usersToAdd = await _userRepository.GetByIdsAsync(candidateIds, cancellationToken);
            if (usersToAdd.Count != candidateIds.Count)
            {
                throw new AppException("One or more selected users were not found.", 404);
            }

            await EnsureNoBlockedUsersAsync(currentUserId, candidateIds, cancellationToken);

            var now = DateTime.UtcNow;
            foreach (var userId in candidateIds)
            {
                await _conversationRepository.AddParticipantAsync(
                    new ConversationParticipant
                    {
                        ConversationId = conversationId,
                        UserId = userId,
                        Role = ParticipantRole.Member,
                        JoinedAt = now
                    },
                    cancellationToken);
            }

            var addedNames = string.Join(", ", usersToAdd.Select(u => u.FullName));
            var systemMessage = new Message
            {
                Id = UuidGenerator.NewUuidV7(),
                ConversationId = conversationId,
                SenderId = currentUserId,
                Content = $"{caller.User.FullName} đã thêm {addedNames} vào nhóm",
                MessageType = MessageType.System,
                CreatedAt = now
            };

            await _messageRepository.AddAsync(systemMessage, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            conversation.LastMessageId = systemMessage.Id;
            conversation.UpdatedAt = now;
            caller.LastReadMessageId = systemMessage.Id;
            caller.LastReadAt = now;
            _conversationRepository.Update(conversation);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var existingMemberIds = existingIds.ToList();
            var allMemberIds = existingMemberIds.Concat(candidateIds).Distinct().ToList();

            var messageDto = await _messageRepository.GetMessageResponseByIdAsync(systemMessage.Id, cancellationToken);
            if (messageDto is not null)
            {
                await _chatNotifier.NotifyMessageReceivedAsync(allMemberIds, messageDto, cancellationToken);
            }

            foreach (var newUserId in candidateIds)
            {
                var newMemberDto = await LoadConversationForUserAsync(conversationId, newUserId, cancellationToken);
                await _chatNotifier.NotifyConversationCreatedAsync([newUserId], newMemberDto, cancellationToken);
            }

            var callerDto = await LoadConversationForUserAsync(conversationId, currentUserId, cancellationToken);
            await NotifyConversationUpdatedPerMemberAsync(conversationId, existingMemberIds, currentUserId, callerDto, cancellationToken);

            return callerDto;
        }

        /// <inheritdoc />
        public async Task RemoveParticipantAsync(
            Guid currentUserId,
            Guid conversationId,
            Guid targetUserId,
            CancellationToken cancellationToken = default)
        {
            var conversation = await _conversationRepository.GetByIdWithParticipantsAsync(conversationId, cancellationToken)
                ?? throw new AppException("Conversation not found.", 404);

            if (conversation.Type != ConversationType.Group)
            {
                throw new AppException("Participants can only be removed from group conversations.", 400);
            }

            var caller = conversation.Participants.FirstOrDefault(p => p.UserId == currentUserId)
                ?? throw new AppException("You are not a participant of this conversation.", 403);

            var isSelfLeave = currentUserId == targetUserId;
            if (!isSelfLeave && caller.Role != ParticipantRole.Admin)
            {
                throw new AppException("Only group admins can remove other participants.", 403);
            }

            var targetParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == targetUserId)
                ?? throw new AppException("Participant not found in this conversation.", 404);

            var targetName = targetParticipant.User.FullName;
            var callerName = caller.User.FullName;

            conversation.Participants.Remove(targetParticipant);
            _conversationRepository.RemoveParticipant(targetParticipant);

            var remainingParticipants = conversation.Participants.ToList();
            if (remainingParticipants.Count == 0)
            {
                await _conversationRepository.DeleteConversationWithMessagesAsync(conversation, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _chatNotifier.NotifyConversationRemovedAsync([targetUserId], conversationId, cancellationToken);
                return;
            }

            // Promote longest-standing remaining member if the last admin left or was removed.
            if (targetParticipant.Role == ParticipantRole.Admin
                && remainingParticipants.All(p => p.Role != ParticipantRole.Admin))
            {
                var nextAdmin = remainingParticipants
                    .OrderBy(p => p.JoinedAt)
                    .ThenBy(p => p.UserId)
                    .First();
                nextAdmin.Role = ParticipantRole.Admin;
            }

            var now = DateTime.UtcNow;
            var systemContent = isSelfLeave
                ? $"{callerName} đã rời khỏi nhóm"
                : $"{callerName} đã xóa {targetName} khỏi nhóm";

            var systemMessage = new Message
            {
                Id = UuidGenerator.NewUuidV7(),
                ConversationId = conversationId,
                SenderId = currentUserId,
                Content = systemContent,
                MessageType = MessageType.System,
                CreatedAt = now
            };

            await _messageRepository.AddAsync(systemMessage, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            conversation.LastMessageId = systemMessage.Id;
            conversation.UpdatedAt = now;
            _conversationRepository.Update(conversation);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _chatNotifier.NotifyConversationRemovedAsync([targetUserId], conversationId, cancellationToken);

            var remainingIds = remainingParticipants.Select(p => p.UserId).ToList();
            var messageDto = await _messageRepository.GetMessageResponseByIdAsync(systemMessage.Id, cancellationToken);
            if (messageDto is not null)
            {
                await _chatNotifier.NotifyMessageReceivedAsync(remainingIds, messageDto, cancellationToken);
            }

            await NotifyConversationUpdatedPerMemberAsync(conversationId, remainingIds, Guid.Empty, null, cancellationToken);
        }

        /// <inheritdoc />
        public async Task MarkAsReadAsync(
            Guid currentUserId,
            Guid conversationId,
            Guid messageId,
            CancellationToken cancellationToken = default)
        {
            var participant = await _conversationRepository.GetParticipantAsync(conversationId, currentUserId, cancellationToken)
                ?? throw new AppException("You are not a participant of this conversation.", 403);

            var message = await _messageRepository.GetByIdAsync(messageId, cancellationToken);
            if (message is null || message.ConversationId != conversationId)
            {
                throw new AppException("Message not found in this conversation.", 404);
            }

            if (participant.LastReadAt.HasValue && message.CreatedAt < participant.LastReadAt.Value)
            {
                return;
            }

            var readAt = DateTime.UtcNow;
            participant.LastReadMessageId = message.Id;
            participant.LastReadAt = message.CreatedAt;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _chatNotifier.NotifyMessageReadAsync(conversationId, currentUserId, message.Id, readAt, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<ConversationResponse> UpdateConversationThemeAsync(
            Guid currentUserId,
            Guid conversationId,
            UpdateConversationThemeRequest request,
            CancellationToken cancellationToken = default)
        {
            var conversation = await _conversationRepository.GetByIdWithParticipantsAsync(conversationId, cancellationToken)
                ?? throw new AppException("Conversation not found.", 404);

            if (!conversation.Participants.Any(p => p.UserId == currentUserId))
            {
                throw new AppException("You are not a participant of this conversation.", 403);
            }

            var normalizedColor = request.ThemeColor.Trim().ToLowerInvariant();
            conversation.ThemeColor = normalizedColor;
            _conversationRepository.Update(conversation);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var participantIds = conversation.Participants.Select(p => p.UserId).ToList();
            await _chatNotifier.NotifyConversationThemeUpdatedAsync(
                participantIds,
                conversationId,
                normalizedColor,
                cancellationToken);

            return await LoadConversationForUserAsync(conversationId, currentUserId, cancellationToken);
        }

        private async Task EnsureNoBlockedUsersAsync(
            Guid currentUserId,
            IReadOnlyCollection<Guid> targetUserIds,
            CancellationToken cancellationToken)
        {
            var friendships = await _friendshipRepository.GetBetweenUserAndTargetsAsync(
                currentUserId,
                targetUserIds,
                cancellationToken);

            if (friendships.Any(f => f.Status == FriendshipStatus.Blocked))
            {
                throw new AppException("Cannot add a user with a block relationship.", 403);
            }
        }

        private async Task<ConversationResponse> LoadConversationForUserAsync(
            Guid conversationId,
            Guid viewerId,
            CancellationToken cancellationToken)
        {
            var dto = await _conversationRepository.GetConversationResponseByIdAsync(
                conversationId,
                viewerId,
                cancellationToken)
                ?? throw new AppException("Failed to load conversation.", 500);

            await EnrichConversationsAsync([dto], viewerId, cancellationToken);
            return dto;
        }

        private async Task NotifyConversationUpdatedPerMemberAsync(
            Guid conversationId,
            IReadOnlyCollection<Guid> memberIds,
            Guid cachedViewerId,
            ConversationResponse? cachedDto,
            CancellationToken cancellationToken)
        {
            foreach (var memberId in memberIds)
            {
                var dto = memberId == cachedViewerId && cachedDto is not null
                    ? cachedDto
                    : await LoadConversationForUserAsync(conversationId, memberId, cancellationToken);

                await _chatNotifier.NotifyConversationUpdatedAsync([memberId], dto, cancellationToken);
            }
        }

        private async Task EnrichConversationsAsync(
            IEnumerable<ConversationResponse> conversations,
            Guid viewerId,
            CancellationToken cancellationToken)
        {
            var conversationList = conversations.ToList();
            if (conversationList.Count == 0)
            {
                return;
            }

            var directCounterpartIds = conversationList
                .Where(c => c.Type == ConversationType.Direct)
                .Select(c => c.Participants.FirstOrDefault(p => p.UserId != viewerId)?.UserId)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToList();

            var blockedByCounterpart = new Dictionary<Guid, bool>();
            var acceptedCounterparts = new HashSet<Guid>();
            if (directCounterpartIds.Count > 0)
            {
                var relationships = await _friendshipRepository.GetBetweenUserAndTargetsAsync(
                    viewerId,
                    directCounterpartIds,
                    cancellationToken) ?? Array.Empty<Friendship>();

                foreach (var rel in relationships)
                {
                    var counterpartId = rel.RequesterId == viewerId ? rel.AddresseeId : rel.RequesterId;
                    if (rel.Status == FriendshipStatus.Blocked)
                    {
                        blockedByCounterpart[counterpartId] = rel.RequesterId == viewerId;
                    }
                    else if (rel.Status == FriendshipStatus.Accepted)
                    {
                        acceptedCounterparts.Add(counterpartId);
                    }
                }
            }

            var allParticipantIds = conversationList
                .SelectMany(c => c.Participants.Select(p => p.UserId))
                .Distinct()
                .ToList();

            var onlineUserSet = (_presenceTracker.GetOnlineUsers(allParticipantIds) ?? Array.Empty<Guid>()).ToHashSet();

            foreach (var conversation in conversationList)
            {
                foreach (var participant in conversation.Participants)
                {
                    participant.IsOnline = participant.IsBot || onlineUserSet.Contains(participant.UserId);
                }

                if (conversation.Type != ConversationType.Direct)
                {
                    continue;
                }

                var counterpart = conversation.Participants.FirstOrDefault(p => p.UserId != viewerId);
                if (counterpart is not null && blockedByCounterpart.TryGetValue(counterpart.UserId, out var blockedByMe))
                {
                    conversation.IsBlocked = true;
                    conversation.BlockedByMe = blockedByMe;
                    conversation.CanVoiceCall = false;
                    conversation.IsOnline = false;
                    conversation.LastSeen = null;
                    counterpart.IsOnline = false;
                    counterpart.LastSeen = null;
                    continue;
                }

                conversation.IsBlocked = false;
                conversation.BlockedByMe = false;
                conversation.IsBot = counterpart?.IsBot ?? false;
                conversation.IsOnline = conversation.IsBot || (counterpart?.IsOnline ?? false);
                conversation.CanVoiceCall = counterpart is not null
                    && !conversation.IsBot
                    && acceptedCounterparts.Contains(counterpart.UserId);
            }
        }

        /// <inheritdoc />
        public async Task<UserSummaryResponse?> GetAiBotProfileAsync(CancellationToken cancellationToken = default)
        {
            if (!_aiSettings.Enabled)
            {
                return null;
            }

            var botUser = await _userRepository.GetByIdAsync(_aiSettings.BotUserId, cancellationToken);
            if (botUser is null || !botUser.IsBot)
            {
                return null;
            }

            var dto = botUser.Adapt<UserSummaryResponse>();
            dto.IsOnline = true;
            return dto;
        }

        /// <inheritdoc />
        public async Task<(ConversationResponse Conversation, bool IsCreated)> GetOrCreateAiBotConversationAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            if (!_aiSettings.Enabled)
            {
                throw new AppException("Trợ lý AI hiện đang tạm ngưng hoạt động.", 503);
            }

            return await GetOrCreateDirectConversationAsync(
                currentUserId,
                _aiSettings.BotUserId,
                cancellationToken);
        }
    }
}
