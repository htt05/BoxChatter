using BoxChatter.API.Extensions;
using BoxChatter.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace BoxChatter.API.Hubs
{
    /// <summary>
    /// SignalR Hub handling real-time chat messaging, presence tracking, typing indicators, and read receipts.
    /// </summary>
    [Authorize]
    public class ChatterHub : Hub
    {
        private readonly IPresenceTracker _presenceTracker;
        private readonly IConversationRepository _conversationRepository;
        private readonly IConversationService _conversationService;
        private readonly IFriendshipRepository _friendshipRepository;
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ChatterHub> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ChatterHub"/> class.
        /// </summary>
        public ChatterHub(
            IPresenceTracker presenceTracker,
            IConversationRepository conversationRepository,
            IConversationService conversationService,
            IFriendshipRepository friendshipRepository,
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            ILogger<ChatterHub> logger)
        {
            _presenceTracker = presenceTracker;
            _conversationRepository = conversationRepository;
            _conversationService = conversationService;
            _friendshipRepository = friendshipRepository;
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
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

            var participant = await _conversationRepository.GetParticipantAsync(conversationId, userId);
            if (participant is null)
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
