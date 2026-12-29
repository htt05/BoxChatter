using BoxChatter.API.Extensions;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;

namespace BoxChatter.API.Hubs
{
    /// <summary>
    /// SignalR Hub handling real-time chat messaging, presence tracking, typing indicators, and read receipts.
    /// </summary>
    [Authorize]
    public class ChatterHub : Hub
    {
        private static readonly TimeSpan _membershipCacheDuration = TimeSpan.FromMinutes(2);

        private readonly IPresenceTracker _presenceTracker;
        private readonly IConversationRepository _conversationRepository;
        private readonly IConversationService _conversationService;
        private readonly ICallService _callService;
        private readonly IFriendshipRepository _friendshipRepository;
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<ChatterHub> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ChatterHub"/> class.
        /// </summary>
        public ChatterHub(
            IPresenceTracker presenceTracker,
            IConversationRepository conversationRepository,
            IConversationService conversationService,
            ICallService callService,
            IFriendshipRepository friendshipRepository,
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IMemoryCache memoryCache,
            ILogger<ChatterHub> logger)
        {
            _presenceTracker = presenceTracker;
            _conversationRepository = conversationRepository;
            _conversationService = conversationService;
            _callService = callService;
            _friendshipRepository = friendshipRepository;
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _memoryCache = memoryCache;
            _logger = logger;
        }

        /// <summary>
        /// Gets the SignalR group name for a user's personal channel.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <returns>The group name.</returns>
        public static string GetUserGroup(Guid userId) => $"user:{userId:D}";

        /// <summary>
        /// Gets the SignalR group name for a conversation channel.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <returns>The group name.</returns>
        public static string GetConversationGroup(Guid conversationId) => $"conv:{conversationId:D}";

        /// <inheritdoc />
        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized connection.");

            await Groups.AddToGroupAsync(Context.ConnectionId, GetUserGroup(userId));

            var conversationIds = await _conversationRepository.GetUserConversationIdsAsync(userId);
            foreach (var conversationId in conversationIds)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, GetConversationGroup(conversationId));
            }

            var isFirstConnection = _presenceTracker.UserConnected(userId, Context.ConnectionId);
            if (isFirstConnection)
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user is not null && !user.IsOnline)
                {
                    user.IsOnline = true;
                    _userRepository.Update(user);
                    await _unitOfWork.SaveChangesAsync();
                }

                var onlineFriendGroups = await GetOnlineFriendGroupsAsync(userId);
                if (onlineFriendGroups.Count > 0)
                {
                    await Clients.Groups(onlineFriendGroups).SendAsync("UserOnline", userId);
                }
            }

            _callService.HandleUserReconnected(userId, Context.ConnectionId);

            var pendingCall = await _callService.GetPendingIncomingCallAsync(userId);
            if (pendingCall is not null)
            {
                await Clients.Caller.SendAsync("IncomingCall", pendingCall);
            }

            await base.OnConnectedAsync();
        }

        /// <inheritdoc />
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (exception is not null)
            {
                _logger.LogDebug(exception, "SignalR client disconnected with error for connection {ConnectionId}", Context.ConnectionId);
            }

            if (Context.User is not null)
            {
                var userId = Context.User.GetCurrentUserId();
                var isLastConnection = _presenceTracker.UserDisconnected(userId, Context.ConnectionId);

                if (isLastConnection)
                {
                    var lastSeen = DateTime.UtcNow;
                    var user = await _userRepository.GetByIdAsync(userId);
                    if (user is not null)
                    {
                        user.IsOnline = false;
                        user.LastSeen = lastSeen;
                        _userRepository.Update(user);
                        await _unitOfWork.SaveChangesAsync();
                    }

                    var onlineFriendGroups = await GetOnlineFriendGroupsAsync(userId);
                    if (onlineFriendGroups.Count > 0)
                    {
                        await Clients.Groups(onlineFriendGroups).SendAsync("UserOffline", userId, lastSeen);
                    }
                }

                await _callService.HandleUserDisconnectedAsync(userId, Context.ConnectionId);
            }

            await base.OnDisconnectedAsync(exception);
        }

        /// <summary>
        /// Joins the SignalR group for a conversation after verifying membership.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        public async Task JoinConversation(Guid conversationId)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            var participant = await _conversationRepository.GetParticipantAsync(conversationId, userId);
            if (participant is null)
            {
                throw new HubException("You are not a participant of this conversation.");
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, GetConversationGroup(conversationId));
        }

        /// <summary>
        /// Leaves the SignalR group for a conversation.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        public async Task LeaveConversation(Guid conversationId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetConversationGroup(conversationId));
        }

        /// <summary>
        /// Broadcasts typing status to other participants in the specified conversation.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="isTyping">Whether the caller is currently typing.</param>
        public async Task SendTyping(Guid conversationId, bool isTyping)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            var cacheKey = $"hub:member:{conversationId:N}:{userId:N}";
            if (!_memoryCache.TryGetValue(cacheKey, out bool isMember))
            {
                var participant = await _conversationRepository.GetParticipantAsync(conversationId, userId);
                isMember = participant is not null;
                if (isMember)
                {
                    _memoryCache.Set(cacheKey, true, _membershipCacheDuration);
                }
            }

            if (!isMember)
            {
                throw new HubException("You are not a participant of this conversation.");
            }

            await Clients.OthersInGroup(GetConversationGroup(conversationId))
                .SendAsync("UserTyping", conversationId, userId, isTyping);
        }

        /// <summary>
        /// Marks messages up to <paramref name="messageId"/> as read and notifies participants.
        /// </summary>
        /// <param name="conversationId">The conversation identifier.</param>
        /// <param name="messageId">The latest read message identifier.</param>
        public async Task MarkAsRead(Guid conversationId, Guid messageId)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            await _conversationService.MarkAsReadAsync(userId, conversationId, messageId);
        }

        /// <summary>
        /// Initiates a 1-1 voice call in the specified direct conversation.
        /// </summary>
        public Task<CallSessionResponse> StartCall(Guid conversationId)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            return ExecuteCallActionAsync(() =>
                _callService.StartCallAsync(userId, conversationId, Context.ConnectionId));
        }

        /// <summary>
        /// Accepts a ringing incoming voice call on the calling tab/device connection.
        /// </summary>
        public Task<CallSessionResponse> AcceptCall(Guid callId)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            return ExecuteCallActionAsync(() =>
                _callService.AcceptCallAsync(userId, callId, Context.ConnectionId));
        }

        /// <summary>
        /// Rejects a ringing incoming voice call.
        /// </summary>
        public Task RejectCall(Guid callId)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            return ExecuteCallActionAsync(() => _callService.RejectCallAsync(userId, callId));
        }

        /// <summary>
        /// Cancels a ringing outgoing voice call.
        /// </summary>
        public Task CancelCall(Guid callId, CallEndReason reason = CallEndReason.CallerCancelled)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            return ExecuteCallActionAsync(() => _callService.CancelCallAsync(userId, callId, reason));
        }

        /// <summary>
        /// Ends an active voice call.
        /// </summary>
        public Task EndCall(Guid callId, CallEndReason reason = CallEndReason.NormalHangup)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            return ExecuteCallActionAsync(() => _callService.EndCallAsync(userId, callId, reason));
        }

        /// <summary>
        /// Relays a WebRTC SDP offer to the other call participant.
        /// </summary>
        public Task SendOffer(Guid callId, string sdp)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            return ExecuteCallActionAsync(() => _callService.RelayOfferAsync(userId, callId, sdp));
        }

        /// <summary>
        /// Relays a WebRTC SDP answer to the other call participant.
        /// </summary>
        public Task SendAnswer(Guid callId, string sdp)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            return ExecuteCallActionAsync(() => _callService.RelayAnswerAsync(userId, callId, sdp));
        }

        /// <summary>
        /// Relays a WebRTC ICE candidate to the other call participant.
        /// </summary>
        public Task SendIceCandidate(Guid callId, string candidate)
        {
            var userId = Context.User?.GetCurrentUserId()
                ?? throw new HubException("Unauthorized.");

            return ExecuteCallActionAsync(() => _callService.RelayIceCandidateAsync(userId, callId, candidate));
        }

        private static async Task<T> ExecuteCallActionAsync<T>(Func<Task<T>> action)
        {
            try
            {
                return await action();
            }
            catch (AppException ex)
            {
                throw new HubException(ex.Message);
            }
        }

        private static async Task ExecuteCallActionAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (AppException ex)
            {
                throw new HubException(ex.Message);
            }
        }

        private async Task<List<string>> GetOnlineFriendGroupsAsync(Guid userId)
        {
            var friendIds = await _friendshipRepository.GetAcceptedFriendIdsAsync(userId);
            if (friendIds.Count == 0)
            {
                return new List<string>();
            }

            var onlineFriendIds = _presenceTracker.GetOnlineUsers(friendIds);
            return onlineFriendIds.Select(GetUserGroup).ToList();
        }
    }
}
