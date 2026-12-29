using System.Security.Cryptography;
using System.Text;
using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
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
    /// Implements 1-1 WebRTC voice call lifecycle, signaling authorization, TURN credentials, and call history messages.
    /// </summary>
    public class CallService : ICallService
    {
        private readonly ICallRepository _callRepository;
        private readonly IConversationRepository _conversationRepository;
        private readonly IFriendshipRepository _friendshipRepository;
        private readonly IMessageRepository _messageRepository;
        private readonly IUserPushSubscriptionRepository _pushSubscriptionRepository;
        private readonly IPresenceTracker _presenceTracker;
        private readonly ICallTracker _callTracker;
        private readonly ICallNotifier _callNotifier;
        private readonly IChatNotifier _chatNotifier;
        private readonly ICallTimeoutScheduler _timeoutScheduler;
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CallService> _logger;
        private readonly CallSettings _callSettings;
        private readonly JwtSettings _jwtSettings;
        private readonly AiSettings _aiSettings;
        private readonly IWebPushService? _webPushService;
        private readonly ICloudflareTurnClient? _cloudflareTurnClient;

        /// <summary>
        /// Initializes a new instance of the <see cref="CallService"/> class.
        /// </summary>
        public CallService(
            ICallRepository callRepository,
            IConversationRepository conversationRepository,
            IFriendshipRepository friendshipRepository,
            IMessageRepository messageRepository,
            IUserPushSubscriptionRepository pushSubscriptionRepository,
            IPresenceTracker presenceTracker,
            ICallTracker callTracker,
            ICallNotifier callNotifier,
            IChatNotifier chatNotifier,
            ICallTimeoutScheduler timeoutScheduler,
            INotificationService notificationService,
            IUnitOfWork unitOfWork,
            ILogger<CallService> logger,
            IOptions<CallSettings> callSettings,
            IOptions<JwtSettings> jwtSettings,
            IOptions<AiSettings>? aiSettings = null,
            IWebPushService? webPushService = null,
            ICloudflareTurnClient? cloudflareTurnClient = null)
        {
            _callRepository = callRepository;
            _conversationRepository = conversationRepository;
            _friendshipRepository = friendshipRepository;
            _messageRepository = messageRepository;
            _pushSubscriptionRepository = pushSubscriptionRepository;
            _presenceTracker = presenceTracker;
            _callTracker = callTracker;
            _callNotifier = callNotifier;
            _chatNotifier = chatNotifier;
            _timeoutScheduler = timeoutScheduler;
            _notificationService = notificationService;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _callSettings = callSettings.Value;
            _jwtSettings = jwtSettings.Value;
            _aiSettings = aiSettings?.Value ?? new AiSettings();
            _webPushService = webPushService;
            _cloudflareTurnClient = cloudflareTurnClient;
        }

        /// <inheritdoc />
        public async Task<IceServersResponse> GetIceServersAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            if (_cloudflareTurnClient?.IsConfigured == true)
            {
                var ttlSeconds = Math.Clamp(_callSettings.TurnCredentialTtlSeconds, 60, 172_800);
                var cloudflareResponse = await _cloudflareTurnClient.GenerateIceServersAsync(
                    currentUserId,
                    ttlSeconds,
                    cancellationToken);
                if (cloudflareResponse is not null && cloudflareResponse.IceServers.Count > 0)
                {
                    return cloudflareResponse;
                }
            }

            return GetIceServers(currentUserId);
        }

        /// <inheritdoc />
        public IceServersResponse GetIceServers(Guid currentUserId)
        {
            var servers = new List<IceServerItemResponse>();
            var stunUrls = _callSettings.StunUrls
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(u => u.Trim())
                .ToList();

            if (stunUrls.Count > 0)
            {
                servers.Add(new IceServerItemResponse { Urls = stunUrls });
            }

            var ttlSeconds = Math.Clamp(_callSettings.TurnCredentialTtlSeconds, 60, 86400);
            var turnUrls = _callSettings.TurnUrls
                .Where(IsConfiguredValue)
                .Select(u => u.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // If non-localhost TURN URLs are configured, drop leftover localhost fallback URLs from base appsettings.
            if (turnUrls.Any(u => !IsLocalhostUrl(u)))
            {
                turnUrls = turnUrls.Where(u => !IsLocalhostUrl(u)).ToList();
            }

            if (turnUrls.Count > 0)
            {
                if (IsConfiguredValue(_callSettings.TurnStaticUsername)
                    && IsConfiguredValue(_callSettings.TurnStaticCredential))
                {
                    servers.Add(new IceServerItemResponse
                    {
                        Urls = turnUrls,
                        Username = _callSettings.TurnStaticUsername.Trim(),
                        Credential = _callSettings.TurnStaticCredential.Trim()
                    });
                    _logger.LogDebug(
                        "Generated static TURN ICE servers ({TurnCount} URLs, {StunCount} STUN URLs) for user {UserId}.",
                        turnUrls.Count,
                        stunUrls.Count,
                        currentUserId);
                }
                else if (IsConfiguredValue(_callSettings.TurnSharedSecret))
                {
                    var expiresUnix = DateTimeOffset.UtcNow.AddSeconds(ttlSeconds).ToUnixTimeSeconds();
                    var username = $"{expiresUnix}:{currentUserId:D}";
                    var secretBytes = Encoding.UTF8.GetBytes(_callSettings.TurnSharedSecret.Trim());
                    var credential = Convert.ToBase64String(
                        HMACSHA1.HashData(secretBytes, Encoding.UTF8.GetBytes(username)));

                    servers.Add(new IceServerItemResponse
                    {
                        Urls = turnUrls,
                        Username = username,
                        Credential = credential
                    });
                    _logger.LogDebug(
                        "Generated HMAC TURN ICE servers ({TurnCount} URLs, {StunCount} STUN URLs) for user {UserId}.",
                        turnUrls.Count,
                        stunUrls.Count,
                        currentUserId);
                }
                else
                {
                    _logger.LogWarning(
                        "TURN URLs are configured ({TurnCount}) but neither static credentials nor TurnSharedSecret are set. Falling back to STUN-only.",
                        turnUrls.Count);
                }
            }
            else
            {
                _logger.LogDebug(
                    "No TURN URLs configured; returning {StunCount} STUN URLs for user {UserId}.",
                    stunUrls.Count,
                    currentUserId);
            }

            return new IceServersResponse
            {
                IceServers = servers,
                TtlSeconds = ttlSeconds
            };
        }

        /// <inheritdoc />
        public async Task<CallSessionResponse> GetCallByIdAsync(
            Guid currentUserId,
            Guid callId,
            CancellationToken cancellationToken = default)
        {
            var call = await _callRepository.GetByIdWithUsersAsync(callId, cancellationToken)
                ?? throw new AppException("Call not found.", 404);

            if (call.CallerId != currentUserId && call.CalleeId != currentUserId)
            {
                throw new AppException("You do not have permission to access this call.", 403);
            }

            return MapToSessionResponse(call);
        }

        /// <inheritdoc />
        public async Task<CallSessionResponse?> GetPendingIncomingCallAsync(
            Guid calleeId,
            CancellationToken cancellationToken = default)
        {
            var snapshot = _callTracker.GetSessionByUserId(calleeId);
            if (snapshot is null || snapshot.Status != CallStatus.Ringing || snapshot.CalleeId != calleeId)
            {
                return null;
            }

            var call = await _callRepository.GetByIdWithUsersAsync(snapshot.CallId, cancellationToken);
            if (call is null || call.Status != CallStatus.Ringing || call.CalleeId != calleeId)
            {
                return null;
            }

            return MapToSessionResponse(call);
        }

        /// <inheritdoc />
        public async Task<CallSessionResponse> StartCallAsync(
            Guid callerId,
            Guid conversationId,
            string? callerConnectionId,
            CancellationToken cancellationToken = default)
        {
            if (!_callSettings.Enabled)
            {
                throw new AppException("Tính năng gọi thoại hiện đang tạm ngưng hoạt động.", 503);
            }

            if (!_callTracker.TryConsumeStartCallPermit(callerId, _callSettings.MaxCallsPerMinutePerUser))
            {
                throw new AppException("Bạn đang gọi quá nhanh, vui lòng thử lại sau ít phút.", 429);
            }

            var conversation = await _conversationRepository.GetByIdWithParticipantsAsync(conversationId, cancellationToken)
                ?? throw new AppException("Conversation not found.", 404);

            if (conversation.Type != ConversationType.Direct)
            {
                throw new AppException("Chỉ hỗ trợ gọi thoại trong cuộc trò chuyện 1-1.", 400);
            }

            var callerParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == callerId)
                ?? throw new AppException("You are not a participant of this conversation.", 403);

            var calleeParticipant = conversation.Participants.FirstOrDefault(p => p.UserId != callerId)
                ?? throw new AppException("Callee not found in this conversation.", 400);

            if (calleeParticipant.User?.IsBot == true || calleeParticipant.UserId == _aiSettings.BotUserId)
            {
                throw new AppException("Không thể gọi thoại cho trợ lý AI.", 400);
            }

            var friendship = await _friendshipRepository.GetBetweenUsersAsync(
                callerId,
                calleeParticipant.UserId,
                cancellationToken);

            if (friendship is null || friendship.Status != FriendshipStatus.Accepted)
            {
                throw new AppException("Chỉ có thể gọi thoại cho bạn bè đã kết bạn.", 403);
            }

            var calleeId = calleeParticipant.UserId;
            var calleeOnline = _presenceTracker.IsOnline(calleeId);
            var calleePushSubs = await _pushSubscriptionRepository.GetByUserIdsAsync([calleeId], cancellationToken);

            if (!calleeOnline && calleePushSubs.Count == 0)
            {
                throw new AppException("Người dùng hiện không thể nhận cuộc gọi.", 409);
            }

            var now = DateTime.UtcNow;
            var callId = UuidGenerator.NewUuidV7();
            var reservation = _callTracker.TryStartRingingSession(
                callId,
                conversationId,
                callerId,
                calleeId,
                callerConnectionId,
                now);

            if (reservation == CallReservationResult.CallerBusy)
            {
                throw new AppException("Bạn đang trong một cuộc gọi khác.", 409);
            }

            var call = new Call
            {
                Id = callId,
                ConversationId = conversationId,
                CallerId = callerId,
                CalleeId = calleeId,
                Status = reservation == CallReservationResult.CalleeBusy ? CallStatus.Busy : CallStatus.Ringing,
                EndReason = reservation == CallReservationResult.CalleeBusy ? CallEndReason.CalleeBusy : CallEndReason.None,
                StartedAt = now,
                EndedAt = reservation == CallReservationResult.CalleeBusy ? now : null,
                DurationSeconds = 0,
                CreatedAt = now
            };

            await _callRepository.AddAsync(call, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            call.Caller = callerParticipant.User!;
            call.Callee = calleeParticipant.User!;
            var response = MapToSessionResponse(call);

            if (reservation == CallReservationResult.CalleeBusy)
            {
                await CreateAndBroadcastCallMessageAsync(conversation, call, now, cancellationToken);
                await _callNotifier.NotifyCallBusyAsync(callerId, response, cancellationToken);
                return response;
            }

            _timeoutScheduler.ScheduleRingingTimeout(
                call.Id,
                TimeSpan.FromSeconds(Math.Clamp(_callSettings.RingingTimeoutSeconds, 10, 120)));

            await _callNotifier.NotifyIncomingCallAsync(calleeId, response, cancellationToken);

            if (calleePushSubs.Count > 0)
            {
                EnqueueIncomingCallPush(call, callerParticipant.User);
            }

            return response;
        }

        /// <inheritdoc />
        public async Task<CallSessionResponse> AcceptCallAsync(
            Guid calleeId,
            Guid callId,
            string calleeConnectionId,
            CancellationToken cancellationToken = default)
        {
            var call = await _callRepository.GetByIdWithUsersAsync(callId, cancellationToken)
                ?? throw new AppException("Call not found.", 404);

            if (call.CalleeId != calleeId)
            {
                throw new AppException("Only the callee can accept this call.", 403);
            }

            if (!_callTracker.TryAcceptSession(callId, calleeId, calleeConnectionId, out _))
            {
                throw new AppException("Cuộc gọi đã kết thúc hoặc đã được trả lời ở thiết bị khác.", 409);
            }

            _timeoutScheduler.CancelAllTimers(callId);
            _timeoutScheduler.ScheduleMaxDurationTimeout(
                callId,
                TimeSpan.FromSeconds(Math.Clamp(_callSettings.MaxCallDurationSeconds, 60, 86400)));

            var now = DateTime.UtcNow;
            call.Status = CallStatus.Active;
            call.AnsweredAt = now;
            _callRepository.Update(call);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var response = MapToSessionResponse(call);
            await _callNotifier.NotifyCallAnsweredElsewhereAsync(calleeId, callId, calleeConnectionId, cancellationToken);
            await _callNotifier.NotifyCallAcceptedAsync(call.CallerId, response, cancellationToken);

            return response;
        }

        /// <inheritdoc />
        public async Task<CallSessionResponse> RejectCallAsync(
            Guid calleeId,
            Guid callId,
            CancellationToken cancellationToken = default)
        {
            var call = await _callRepository.GetByIdWithUsersAsync(callId, cancellationToken)
                ?? throw new AppException("Call not found.", 404);

            if (call.CalleeId != calleeId)
            {
                throw new AppException("Only the callee can reject this call.", 403);
            }

            if (call.Status != CallStatus.Ringing)
            {
                return MapToSessionResponse(call);
            }

            return await FinalizeCallAsync(call, CallStatus.Rejected, CallEndReason.CalleeRejected, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<CallSessionResponse> RejectCallByPushTokenAsync(
            Guid callId,
            string token,
            CancellationToken cancellationToken = default)
        {
            var call = await _callRepository.GetByIdWithUsersAsync(callId, cancellationToken)
                ?? throw new AppException("Call not found.", 404);

            var secret = GetPushSigningSecret();
            var isValid = CallPushTokenHelper.ValidateRejectToken(
                token,
                call.Id,
                call.CalleeId,
                secret,
                DateTime.UtcNow);

            if (!isValid)
            {
                throw new AppException("Invalid or expired call reject token.", 401);
            }

            if (call.Status != CallStatus.Ringing)
            {
                return MapToSessionResponse(call);
            }

            return await FinalizeCallAsync(call, CallStatus.Rejected, CallEndReason.CalleeRejected, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<CallSessionResponse> CancelCallAsync(
            Guid callerId,
            Guid callId,
            CallEndReason reason = CallEndReason.CallerCancelled,
            CancellationToken cancellationToken = default)
        {
            var call = await _callRepository.GetByIdWithUsersAsync(callId, cancellationToken)
                ?? throw new AppException("Call not found.", 404);

            if (call.CallerId != callerId)
            {
                throw new AppException("Only the caller can cancel this call.", 403);
            }

            if (call.Status != CallStatus.Ringing)
            {
                return MapToSessionResponse(call);
            }

            return await FinalizeCallAsync(call, CallStatus.Cancelled, reason, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<CallSessionResponse> EndCallAsync(
            Guid userId,
            Guid callId,
            CallEndReason reason = CallEndReason.NormalHangup,
            CancellationToken cancellationToken = default)
        {
            var call = await _callRepository.GetByIdWithUsersAsync(callId, cancellationToken)
                ?? throw new AppException("Call not found.", 404);

            if (call.CallerId != userId && call.CalleeId != userId)
            {
                throw new AppException("You are not a participant of this call.", 403);
            }

            if (call.Status == CallStatus.Ringing)
            {
                var status = userId == call.CallerId ? CallStatus.Cancelled : CallStatus.Rejected;
                var endReason = userId == call.CallerId ? CallEndReason.CallerCancelled : CallEndReason.CalleeRejected;
                return await FinalizeCallAsync(call, status, endReason, cancellationToken);
            }

            if (call.Status != CallStatus.Active)
            {
                return MapToSessionResponse(call);
            }

            return await FinalizeCallAsync(call, CallStatus.Ended, reason, cancellationToken);
        }

        /// <inheritdoc />
        public async Task HandleRingingTimeoutAsync(Guid callId, CancellationToken cancellationToken = default)
        {
            var snapshot = _callTracker.GetSessionByCallId(callId);
            if (snapshot is null || snapshot.Status != CallStatus.Ringing)
            {
                return;
            }

            var call = await _callRepository.GetByIdWithUsersAsync(callId, cancellationToken);
            if (call is null || call.Status != CallStatus.Ringing)
            {
                _callTracker.TryEndSession(callId, out _);
                return;
            }

            await FinalizeCallAsync(call, CallStatus.Missed, CallEndReason.NoAnswerTimeout, cancellationToken);
        }

        /// <inheritdoc />
        public async Task HandleDisconnectGraceTimeoutAsync(
            Guid callId,
            Guid disconnectedUserId,
            CancellationToken cancellationToken = default)
        {
            var snapshot = _callTracker.GetSessionByCallId(callId);
            if (snapshot is null || snapshot.Status != CallStatus.Active)
            {
                return;
            }

            if (_presenceTracker.IsOnline(disconnectedUserId))
            {
                return;
            }

            var call = await _callRepository.GetByIdWithUsersAsync(callId, cancellationToken);
            if (call is null || call.Status != CallStatus.Active)
            {
                _callTracker.TryEndSession(callId, out _);
                return;
            }

            await FinalizeCallAsync(call, CallStatus.Ended, CallEndReason.ParticipantDisconnected, cancellationToken);
        }

        /// <inheritdoc />
        public async Task HandleMaxDurationTimeoutAsync(Guid callId, CancellationToken cancellationToken = default)
        {
            var call = await _callRepository.GetByIdWithUsersAsync(callId, cancellationToken);
            if (call is null || call.Status != CallStatus.Active)
            {
                _callTracker.TryEndSession(callId, out _);
                return;
            }

            await FinalizeCallAsync(call, CallStatus.Ended, CallEndReason.MaxDurationReached, cancellationToken);
        }

        /// <inheritdoc />
        public void HandleUserReconnected(Guid userId, string connectionId)
        {
            if (_callTracker.TryUpdateParticipantConnection(userId, connectionId, out var snapshot)
                && snapshot is not null)
            {
                _timeoutScheduler.CancelDisconnectGraceTimeout(snapshot.CallId, userId);
            }
        }

        /// <inheritdoc />
        public async Task HandleUserDisconnectedAsync(
            Guid userId,
            string connectionId,
            CancellationToken cancellationToken = default)
        {
            var snapshot = _callTracker.GetSessionByUserId(userId);
            if (snapshot is null)
            {
                return;
            }

            if (snapshot.Status == CallStatus.Ringing && snapshot.CallerId == userId)
            {
                if (!_presenceTracker.IsOnline(userId))
                {
                    await CancelCallAsync(userId, snapshot.CallId, CallEndReason.ParticipantDisconnected, cancellationToken);
                }

                return;
            }

            if (snapshot.Status != CallStatus.Active)
            {
                return;
            }

            var isBoundConnection = (snapshot.CallerId == userId && snapshot.CallerConnectionId == connectionId)
                || (snapshot.CalleeId == userId && snapshot.CalleeConnectionId == connectionId);

            if (!isBoundConnection)
            {
                return;
            }

            var otherUserId = snapshot.CallerId == userId ? snapshot.CalleeId : snapshot.CallerId;
            if (!_presenceTracker.IsOnline(userId) && !_presenceTracker.IsOnline(otherUserId))
            {
                await EndCallAsync(userId, snapshot.CallId, CallEndReason.ParticipantDisconnected, cancellationToken);
                return;
            }

            _timeoutScheduler.ScheduleDisconnectGraceTimeout(
                snapshot.CallId,
                userId,
                TimeSpan.FromSeconds(Math.Clamp(_callSettings.ReconnectGraceSeconds, 3, 60)));
        }

        /// <inheritdoc />
        public async Task RelayOfferAsync(
            Guid senderId,
            Guid callId,
            string sdp,
            CancellationToken cancellationToken = default)
        {
            ValidateSignalingPayload(senderId, sdp, _callSettings.MaxSdpLength, "SDP");
            var (targetUserId, targetConnectionId) = ResolveSignalingTarget(senderId, callId);
            await _callNotifier.RelayOfferAsync(targetUserId, targetConnectionId, callId, sdp, cancellationToken);
        }

        /// <inheritdoc />
        public async Task RelayAnswerAsync(
            Guid senderId,
            Guid callId,
            string sdp,
            CancellationToken cancellationToken = default)
        {
            ValidateSignalingPayload(senderId, sdp, _callSettings.MaxSdpLength, "SDP");
            var (targetUserId, targetConnectionId) = ResolveSignalingTarget(senderId, callId);
            await _callNotifier.RelayAnswerAsync(targetUserId, targetConnectionId, callId, sdp, cancellationToken);
        }

        /// <inheritdoc />
        public async Task RelayIceCandidateAsync(
            Guid senderId,
            Guid callId,
            string candidate,
            CancellationToken cancellationToken = default)
        {
            ValidateSignalingPayload(senderId, candidate, _callSettings.MaxIceCandidateLength, "ICE candidate");
            var (targetUserId, targetConnectionId) = ResolveSignalingTarget(senderId, callId);
            await _callNotifier.RelayIceCandidateAsync(targetUserId, targetConnectionId, callId, candidate, cancellationToken);
        }

        private void ValidateSignalingPayload(Guid senderId, string payload, int maxLength, string label)
        {
            if (string.IsNullOrWhiteSpace(payload) || payload.Length > maxLength)
            {
                throw new AppException($"Invalid {label} payload size.", 400);
            }

            if (!_callTracker.TryConsumeSignalingPermit(senderId, _callSettings.MaxSignalingPacketsPerMinute))
            {
                throw new AppException("Too many signaling messages sent. Please slow down.", 429);
            }
        }

        private (Guid TargetUserId, string? TargetConnectionId) ResolveSignalingTarget(Guid senderId, Guid callId)
        {
            var snapshot = _callTracker.GetSessionByCallId(callId)
                ?? throw new AppException("Active call session not found.", 404);

            if (snapshot.Status != CallStatus.Active && snapshot.Status != CallStatus.Ringing)
            {
                throw new AppException("Call is no longer active.", 409);
            }

            if (snapshot.CallerId == senderId)
            {
                return (snapshot.CalleeId, snapshot.CalleeConnectionId);
            }

            if (snapshot.CalleeId == senderId)
            {
                return (snapshot.CallerId, snapshot.CallerConnectionId);
            }

            throw new AppException("You are not a participant of this call.", 403);
        }

        private async Task<CallSessionResponse> FinalizeCallAsync(
            Call call,
            CallStatus finalStatus,
            CallEndReason reason,
            CancellationToken cancellationToken)
        {
            if (!_callTracker.TryEndSession(call.Id, out var removed))
            {
                return MapToSessionResponse(call);
            }

            _timeoutScheduler.CancelAllTimers(call.Id);

            var now = DateTime.UtcNow;
            call.Status = finalStatus;
            call.EndReason = reason;
            call.EndedAt = now;

            var answeredAt = call.AnsweredAt ?? removed?.AnsweredAt;
            if (answeredAt.HasValue)
            {
                call.AnsweredAt = answeredAt.Value;
                call.DurationSeconds = Math.Max(0, (int)Math.Round((now - answeredAt.Value).TotalSeconds));
            }
            else
            {
                call.DurationSeconds = 0;
            }

            _callRepository.Update(call);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var conversation = await _conversationRepository.GetByIdWithParticipantsAsync(call.ConversationId, cancellationToken);
            if (conversation is not null)
            {
                await CreateAndBroadcastCallMessageAsync(conversation, call, now, cancellationToken);
            }

            var response = MapToSessionResponse(call);
            var participants = new[] { call.CallerId, call.CalleeId };

            switch (finalStatus)
            {
                case CallStatus.Rejected:
                    await _callNotifier.NotifyCallRejectedAsync(participants, response, cancellationToken);
                    break;
                case CallStatus.Cancelled:
                    await _callNotifier.NotifyCallCancelledAsync(participants, response, cancellationToken);
                    break;
                case CallStatus.Missed:
                    await _callNotifier.NotifyCallMissedAsync(participants, response, cancellationToken);
                    await HandleMissedCallNotificationAsync(call, cancellationToken);
                    break;
                default:
                    await _callNotifier.NotifyCallEndedAsync(participants, response, cancellationToken);
                    break;
            }

            return response;
        }

        private async Task CreateAndBroadcastCallMessageAsync(
            Conversation conversation,
            Call call,
            DateTime nowUtc,
            CancellationToken cancellationToken)
        {
            var message = new Message
            {
                Id = UuidGenerator.NewUuidV7(),
                ConversationId = call.ConversationId,
                SenderId = call.CallerId,
                Content = FormatCallSummaryText(call.Status, call.DurationSeconds),
                MessageType = MessageType.Call,
                CallId = call.Id,
                IsDeleted = false,
                CreatedAt = nowUtc
            };

            await _messageRepository.AddAsync(message, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            conversation.LastMessageId = message.Id;
            conversation.UpdatedAt = nowUtc;

            var callerParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == call.CallerId);
            if (callerParticipant is not null)
            {
                callerParticipant.LastReadMessageId = message.Id;
                callerParticipant.LastReadAt = nowUtc;
            }

            // FR-07: Only missed calls should count as unread for the callee.
            if (call.Status != CallStatus.Missed)
            {
                var calleeParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == call.CalleeId);
                if (calleeParticipant is not null)
                {
                    calleeParticipant.LastReadMessageId = message.Id;
                    calleeParticipant.LastReadAt = nowUtc;
                }
            }

            _conversationRepository.Update(conversation);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var projected = await _messageRepository.GetMessageResponseByIdAsync(message.Id, cancellationToken);
            if (projected is not null)
            {
                var participantIds = conversation.Participants.Select(p => p.UserId).ToList();
                await _chatNotifier.NotifyMessageReceivedAsync(participantIds, projected, cancellationToken);
            }
        }

        private async Task HandleMissedCallNotificationAsync(Call call, CancellationToken cancellationToken)
        {
            try
            {
                await _notificationService.CreateAndNotifyAsync(
                    call.CalleeId,
                    call.CallerId,
                    NotificationType.MissedCall,
                    call.ConversationId,
                    call.Id,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create missed call notification for call {CallId}.", call.Id);
            }

            if (_webPushService is not null && !_presenceTracker.IsOnline(call.CalleeId))
            {
                var callerName = string.IsNullOrWhiteSpace(call.Caller?.FullName) ? "Bạn bè" : call.Caller.FullName;
                _webPushService.EnqueueMessagePush(new PushDispatchWorkItem(
                    [call.CalleeId],
                    call.ConversationId,
                    callerName,
                    "Bạn có cuộc gọi nhỡ",
                    call.Caller?.AvatarUrl,
                    PayloadType: "message",
                    Tag: $"boxchatter-missed-{call.Id:D}",
                    TargetUrl: $"/messages?conv={call.ConversationId:D}"));
            }
        }

        private void EnqueueIncomingCallPush(Call call, User caller)
        {
            if (_webPushService is null)
            {
                return;
            }

            var signingSecret = GetPushSigningSecret();
            var ttl = Math.Clamp(_callSettings.RingingTimeoutSeconds, 15, 60);
            var tokenTtl = Math.Max(ttl, Math.Clamp(_callSettings.PushRejectTokenTtlSeconds, 30, 120));
            var rejectToken = CallPushTokenHelper.GenerateRejectToken(
                call.Id,
                call.CalleeId,
                DateTime.UtcNow.AddSeconds(tokenTtl),
                signingSecret);

            var apiBase = _callSettings.PublicApiBaseUrl?.Trim().TrimEnd('/') ?? string.Empty;
            var rejectUrl = string.IsNullOrEmpty(apiBase)
                ? null
                : $"{apiBase}/api/calls/{call.Id:D}/reject-push";

            var callerName = string.IsNullOrWhiteSpace(caller.FullName) ? caller.Username : caller.FullName;
            _webPushService.EnqueueMessagePush(new PushDispatchWorkItem(
                [call.CalleeId],
                call.ConversationId,
                callerName,
                "Cuộc gọi thoại đến...",
                caller.AvatarUrl,
                PayloadType: "incoming-call",
                TimeToLiveSeconds: ttl,
                Tag: $"boxchatter-call-{call.Id:D}",
                RequireInteraction: true,
                TargetUrl: $"/messages?conv={call.ConversationId:D}&call={call.Id:D}&callAction=ring",
                CallId: call.Id,
                RejectUrl: rejectUrl,
                RejectToken: rejectToken,
                Actions:
                [
                    new PushNotificationAction("accept", "Nhấc máy"),
                    new PushNotificationAction("reject", "Từ chối")
                ]));
        }

        private string GetPushSigningSecret()
        {
            return !string.IsNullOrWhiteSpace(_jwtSettings.SecretKey)
                ? _jwtSettings.SecretKey
                : _callSettings.TurnSharedSecret;
        }

        private static bool IsConfiguredValue(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var trimmed = value.Trim();
            return !trimmed.StartsWith("<SET_IN_", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsLocalhostUrl(string url)
        {
            return url.Contains("localhost", StringComparison.OrdinalIgnoreCase)
                || url.Contains("127.0.0.1", StringComparison.Ordinal);
        }

        private static string FormatCallSummaryText(CallStatus status, int durationSeconds)
        {
            return status switch
            {
                CallStatus.Ended => $"Cuộc gọi thoại {FormatDuration(durationSeconds)}",
                CallStatus.Missed => "Cuộc gọi nhỡ",
                CallStatus.Rejected => "Đã từ chối",
                CallStatus.Cancelled => "Đã hủy",
                CallStatus.Busy => "Máy bận",
                _ => "Cuộc gọi thoại đã kết thúc"
            };
        }

        private static string FormatDuration(int totalSeconds)
        {
            var clamped = Math.Max(0, totalSeconds);
            var span = TimeSpan.FromSeconds(clamped);
            return span.TotalHours >= 1
                ? $"{(int)span.TotalHours:00}:{span.Minutes:00}:{span.Seconds:00}"
                : $"{span.Minutes:00}:{span.Seconds:00}";
        }

        private static CallSessionResponse MapToSessionResponse(Call call)
        {
            return new CallSessionResponse
            {
                Id = call.Id,
                ConversationId = call.ConversationId,
                Caller = new MessageSenderResponse
                {
                    Id = call.Caller.Id,
                    Username = call.Caller.Username,
                    FullName = call.Caller.FullName,
                    AvatarUrl = call.Caller.AvatarUrl,
                    IsBot = call.Caller.IsBot
                },
                Callee = new MessageSenderResponse
                {
                    Id = call.Callee.Id,
                    Username = call.Callee.Username,
                    FullName = call.Callee.FullName,
                    AvatarUrl = call.Callee.AvatarUrl,
                    IsBot = call.Callee.IsBot
                },
                Status = call.Status,
                EndReason = call.EndReason,
                StartedAt = call.StartedAt,
                AnsweredAt = call.AnsweredAt,
                EndedAt = call.EndedAt,
                DurationSeconds = call.DurationSeconds
            };
        }
    }
}
