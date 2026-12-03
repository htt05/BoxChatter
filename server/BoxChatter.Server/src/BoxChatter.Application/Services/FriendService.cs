using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;

namespace BoxChatter.Application.Services
{
    /// <summary>
    /// Implements friend requests, friend lists, suggestions, unfriending, and block management.
    /// </summary>
    public class FriendService : IFriendService
    {
        private readonly IUserRepository _userRepository;
        private readonly IFriendshipRepository _friendshipRepository;
        private readonly IPresenceTracker _presenceTracker;
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;

        /// <summary>
        /// Initializes a new instance of the <see cref="FriendService"/> class.
        /// </summary>
        /// <param name="userRepository">The user repository.</param>
        /// <param name="friendshipRepository">The friendship repository.</param>
        /// <param name="presenceTracker">The real-time connection presence tracker.</param>
        /// <param name="notificationService">The real-time notification service.</param>
        /// <param name="unitOfWork">The unit of work for atomic persistence.</param>
        public FriendService(
            IUserRepository userRepository,
            IFriendshipRepository friendshipRepository,
            IPresenceTracker presenceTracker,
            INotificationService notificationService,
            IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _friendshipRepository = friendshipRepository;
            _presenceTracker = presenceTracker;
            _notificationService = notificationService;
            _unitOfWork = unitOfWork;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<FriendItemResponse>> GetFriendsAsync(
            Guid currentUserId,
            string? query = null,
            CancellationToken cancellationToken = default)
        {
            var friendships = await _friendshipRepository.GetAcceptedFriendshipsAsync(
                currentUserId,
                query,
                cancellationToken);

            if (friendships.Count == 0)
            {
                return Array.Empty<FriendItemResponse>();
            }

            var friendEntries = friendships
                .Select(f => new
                {
                    User = f.RequesterId == currentUserId ? f.Addressee : f.Requester,
                    f.UpdatedAt
                })
                .ToList();

            var friendIds = friendEntries.Select(x => x.User.Id).ToList();
            var onlineUserIds = _presenceTracker.GetOnlineUsers(friendIds).ToHashSet();
            var mutualCounts = await _friendshipRepository.GetMutualFriendCountsAsync(
                currentUserId,
                friendIds,
                cancellationToken);

            return friendEntries
                .Select(x => new FriendItemResponse
                {
                    Id = x.User.Id,
                    Username = x.User.Username,
                    FullName = x.User.FullName,
                    AvatarUrl = x.User.AvatarUrl,
                    Bio = x.User.Bio,
                    IsOnline = onlineUserIds.Contains(x.User.Id),
                    LastSeen = x.User.LastSeen,
                    MutualFriendsCount = mutualCounts.GetValueOrDefault(x.User.Id, 0),
                    FriendsSince = x.UpdatedAt
                })
                .OrderByDescending(x => x.IsOnline)
                .ThenBy(x => x.FullName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<FriendSuggestionItemResponse>> GetSuggestionsAsync(
            Guid currentUserId,
            int limit = 12,
            CancellationToken cancellationToken = default)
        {
            var clampedLimit = Math.Clamp(limit, 1, 50);
            return await _friendshipRepository.GetSuggestedUsersAsync(
                currentUserId,
                clampedLimit,
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<FriendRequestItemResponse>> GetRequestsAsync(
            Guid currentUserId,
            string type = "received",
            CancellationToken cancellationToken = default)
        {
            var normalizedType = string.IsNullOrWhiteSpace(type) ? "received" : type.Trim().ToLowerInvariant();
            if (normalizedType is not ("received" or "sent"))
            {
                throw new AppException("Invalid request type. Allowed values: received, sent.", 400);
            }

            var isReceived = normalizedType == "received";
            var friendships = await _friendshipRepository.GetPendingRequestsAsync(
                currentUserId,
                isReceived,
                cancellationToken);

            if (friendships.Count == 0)
            {
                return Array.Empty<FriendRequestItemResponse>();
            }

            var counterpartIds = friendships
                .Select(f => isReceived ? f.RequesterId : f.AddresseeId)
                .ToList();

            var mutualCounts = await _friendshipRepository.GetMutualFriendCountsAsync(
                currentUserId,
                counterpartIds,
                cancellationToken);

            return friendships.Select(f =>
            {
                var counterpart = isReceived ? f.Requester : f.Addressee;
                return new FriendRequestItemResponse
                {
                    RequestId = f.Id,
                    UserId = counterpart.Id,
                    Username = counterpart.Username,
                    FullName = counterpart.FullName,
                    AvatarUrl = counterpart.AvatarUrl,
                    MutualFriendsCount = mutualCounts.GetValueOrDefault(counterpart.Id, 0),
                    CreatedAt = f.CreatedAt
                };
            }).ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BlockedUserItemResponse>> GetBlockedUsersAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            var blocked = await _friendshipRepository.GetBlockedFriendshipsAsync(currentUserId, cancellationToken);
            return blocked.Select(f => new BlockedUserItemResponse
            {
                Id = f.Addressee.Id,
                Username = f.Addressee.Username,
                FullName = f.Addressee.FullName,
                AvatarUrl = f.Addressee.AvatarUrl,
                BlockedAt = f.UpdatedAt
            }).ToList();
        }

        /// <inheritdoc />
        public async Task<FriendRequestItemResponse> SendRequestAsync(
            Guid currentUserId,
            Guid targetId,
            CancellationToken cancellationToken = default)
        {
            if (currentUserId == targetId)
            {
                throw new AppException("You cannot send a friend request to yourself.", 400);
            }

            var targetUser = await _userRepository.GetByIdAsync(targetId, cancellationToken);
            if (targetUser is null)
            {
                throw new AppException("Target user not found.", 404);
            }

            var existing = await _friendshipRepository.GetBetweenUsersAsync(currentUserId, targetId, cancellationToken);
            if (existing is not null)
            {
                var message = existing.Status switch
                {
                    FriendshipStatus.Accepted => "You are already friends with this user.",
                    FriendshipStatus.Pending => "A pending friend request already exists between you and this user.",
                    FriendshipStatus.Blocked => "Cannot send friend request due to a block relationship.",
                    _ => "A relationship already exists between you and this user."
                };
                throw new AppException(message, 409);
            }

            var now = DateTime.UtcNow;
            var friendship = new Friendship
            {
                Id = UuidGenerator.NewUuidV7(),
                RequesterId = currentUserId,
                AddresseeId = targetId,
                Status = FriendshipStatus.Pending,
                CreatedAt = now,
                UpdatedAt = now
            };

            await _friendshipRepository.AddAsync(friendship, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notificationService.CreateAndNotifyAsync(
                targetId,
                currentUserId,
                NotificationType.FriendRequest,
                currentUserId,
                null,
                cancellationToken);

            var mutualCounts = await _friendshipRepository.GetMutualFriendCountsAsync(
                currentUserId,
                [targetId],
                cancellationToken);

            return new FriendRequestItemResponse
            {
                RequestId = friendship.Id,
                UserId = targetUser.Id,
                Username = targetUser.Username,
                FullName = targetUser.FullName,
                AvatarUrl = targetUser.AvatarUrl,
                MutualFriendsCount = mutualCounts.GetValueOrDefault(targetId, 0),
                CreatedAt = friendship.CreatedAt
            };
        }

        /// <inheritdoc />
        public async Task CancelRequestAsync(
            Guid currentUserId,
            Guid targetId,
            CancellationToken cancellationToken = default)
        {
            var existing = await _friendshipRepository.GetBetweenUsersAsync(currentUserId, targetId, cancellationToken);
            if (existing is null || existing.Status != FriendshipStatus.Pending || existing.RequesterId != currentUserId)
            {
                throw new AppException("Pending outgoing friend request not found.", 404);
            }

            _friendshipRepository.Remove(existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notificationService.RemoveFriendRequestNotificationAsync(
                targetId,
                currentUserId,
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task AcceptRequestAsync(
            Guid currentUserId,
            Guid requestId,
            CancellationToken cancellationToken = default)
        {
            var friendship = await GetPendingIncomingRequestOrThrowAsync(currentUserId, requestId, cancellationToken);

            friendship.Status = FriendshipStatus.Accepted;
            friendship.UpdatedAt = DateTime.UtcNow;

            _friendshipRepository.Update(friendship);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notificationService.CreateAndNotifyAsync(
                friendship.RequesterId,
                currentUserId,
                NotificationType.FriendAccepted,
                currentUserId,
                null,
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task DeclineRequestAsync(
            Guid currentUserId,
            Guid requestId,
            CancellationToken cancellationToken = default)
        {
            var friendship = await GetPendingIncomingRequestOrThrowAsync(currentUserId, requestId, cancellationToken);

            _friendshipRepository.Remove(friendship);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task UnfriendAsync(
            Guid currentUserId,
            Guid friendId,
            CancellationToken cancellationToken = default)
        {
            if (currentUserId == friendId)
            {
                throw new AppException("You cannot unfriend yourself.", 400);
            }

            var existing = await _friendshipRepository.GetBetweenUsersAsync(currentUserId, friendId, cancellationToken);
            if (existing is null || existing.Status != FriendshipStatus.Accepted)
            {
                throw new AppException("Friendship not found.", 404);
            }

            _friendshipRepository.Remove(existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task BlockUserAsync(
            Guid currentUserId,
            Guid targetId,
            CancellationToken cancellationToken = default)
        {
            if (currentUserId == targetId)
            {
                throw new AppException("You cannot block yourself.", 400);
            }

            var targetUser = await _userRepository.GetByIdAsync(targetId, cancellationToken);
            if (targetUser is null)
            {
                throw new AppException("Target user not found.", 404);
            }

            var existing = await _friendshipRepository.GetBetweenUsersAsync(currentUserId, targetId, cancellationToken);
            var now = DateTime.UtcNow;

            if (existing is null)
            {
                var blockRecord = new Friendship
                {
                    Id = UuidGenerator.NewUuidV7(),
                    RequesterId = currentUserId,
                    AddresseeId = targetId,
                    Status = FriendshipStatus.Blocked,
                    CreatedAt = now,
                    UpdatedAt = now
                };

                await _friendshipRepository.AddAsync(blockRecord, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return;
            }

            if (existing.Status == FriendshipStatus.Blocked)
            {
                if (existing.RequesterId == currentUserId)
                {
                    throw new AppException("User is already blocked.", 409);
                }

                // Target user had already blocked currentUserId; hide existence of blocker.
                throw new AppException("Target user not found.", 404);
            }

            existing.RequesterId = currentUserId;
            existing.AddresseeId = targetId;
            existing.Status = FriendshipStatus.Blocked;
            existing.UpdatedAt = now;

            _friendshipRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task UnblockUserAsync(
            Guid currentUserId,
            Guid targetId,
            CancellationToken cancellationToken = default)
        {
            var existing = await _friendshipRepository.GetBetweenUsersAsync(currentUserId, targetId, cancellationToken);
            if (existing is null || existing.Status != FriendshipStatus.Blocked || existing.RequesterId != currentUserId)
            {
                throw new AppException("Blocked user record not found.", 404);
            }

            _friendshipRepository.Remove(existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        private async Task<Friendship> GetPendingIncomingRequestOrThrowAsync(
            Guid currentUserId,
            Guid requestId,
            CancellationToken cancellationToken)
        {
            var friendship = await _friendshipRepository.GetByIdAsync(requestId, cancellationToken);
            if (friendship is null)
            {
                throw new AppException("Friend request not found.", 404);
            }

            if (friendship.AddresseeId != currentUserId)
            {
                throw new AppException("You are not authorized to respond to this friend request.", 403);
            }

            if (friendship.Status != FriendshipStatus.Pending)
            {
                throw new AppException("This friend request is no longer pending.", 409);
            }

            return friendship;
        }
    }
}
