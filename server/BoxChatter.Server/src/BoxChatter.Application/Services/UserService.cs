using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace BoxChatter.Application.Services
{
    /// <summary>
    /// Implements user profile viewing, editing, search, and friend-list retrieval.
    /// </summary>
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IFriendshipRepository _friendshipRepository;
        private readonly IFileStorageService _fileStorageService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<UserService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserService"/> class.
        /// </summary>
        /// <param name="userRepository">The user repository.</param>
        /// <param name="friendshipRepository">The friendship repository.</param>
        /// <param name="fileStorageService">The media storage service for old asset cleanup.</param>
        /// <param name="unitOfWork">The unit of work for persistence.</param>
        /// <param name="logger">The logger instance.</param>
        public UserService(
            IUserRepository userRepository,
            IFriendshipRepository friendshipRepository,
            IFileStorageService fileStorageService,
            IUnitOfWork unitOfWork,
            ILogger<UserService> logger)
        {
            _userRepository = userRepository;
            _friendshipRepository = friendshipRepository;
            _fileStorageService = fileStorageService;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<UserProfileResponse> GetProfileAsync(
            Guid currentUserId,
            Guid targetUserId,
            CancellationToken cancellationToken = default)
        {
            var targetUser = await _userRepository.GetByIdAsync(targetUserId, cancellationToken);
            if (targetUser is null)
            {
                throw new AppException("User not found.", 404);
            }

            if (currentUserId == targetUserId)
            {
                var selfFriendsCount = await _friendshipRepository.GetFriendsCountAsync(targetUserId, cancellationToken);
                return new UserProfileResponse
                {
                    Id = targetUser.Id,
                    Username = targetUser.Username,
                    FullName = targetUser.FullName,
                    AvatarUrl = targetUser.AvatarUrl,
                    CoverUrl = targetUser.CoverUrl,
                    Bio = targetUser.Bio,
                    IsOnline = targetUser.IsOnline,
                    LastSeen = targetUser.LastSeen,
                    FriendsCount = selfFriendsCount,
                    MutualFriendsCount = 0,
                    RelationshipStatus = RelationshipStatus.Self,
                    FriendshipId = null
                };
            }

            var friendship = await _friendshipRepository.GetBetweenUsersAsync(currentUserId, targetUserId, cancellationToken);
            if (RelationshipStatusHelper.IsBlockedByTarget(currentUserId, friendship))
            {
                throw new AppException("User not found.", 404);
            }

            var (relationshipStatus, friendshipId) = RelationshipStatusHelper.Resolve(
                currentUserId,
                targetUserId,
                friendship);

            if (relationshipStatus == RelationshipStatus.BlockedByMe)
            {
                return new UserProfileResponse
                {
                    Id = targetUser.Id,
                    Username = targetUser.Username,
                    FullName = targetUser.FullName,
                    AvatarUrl = targetUser.AvatarUrl,
                    CoverUrl = null,
                    Bio = null,
                    IsOnline = false,
                    LastSeen = null,
                    FriendsCount = 0,
                    MutualFriendsCount = 0,
                    RelationshipStatus = RelationshipStatus.BlockedByMe,
                    FriendshipId = friendshipId
                };
            }

            var friendsCount = await _friendshipRepository.GetFriendsCountAsync(targetUserId, cancellationToken);
            var mutualCounts = await _friendshipRepository.GetMutualFriendCountsAsync(
                currentUserId,
                [targetUserId],
                cancellationToken);

            return new UserProfileResponse
            {
                Id = targetUser.Id,
                Username = targetUser.Username,
                FullName = targetUser.FullName,
                AvatarUrl = targetUser.AvatarUrl,
                CoverUrl = targetUser.CoverUrl,
                Bio = targetUser.Bio,
                IsOnline = targetUser.IsOnline,
                LastSeen = targetUser.LastSeen,
                FriendsCount = friendsCount,
                MutualFriendsCount = mutualCounts.GetValueOrDefault(targetUserId, 0),
                RelationshipStatus = relationshipStatus,
                FriendshipId = friendshipId
            };
        }

        /// <inheritdoc />
        public async Task<UserProfileResponse> UpdateProfileAsync(
            Guid currentUserId,
            UpdateProfileRequest request,
            CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetByIdAsync(currentUserId, cancellationToken);
            if (user is null)
            {
                throw new AppException("User not found.", 404);
            }

            var oldAvatarPublicId = user.AvatarPublicId;
            var oldCoverPublicId = user.CoverPublicId;

            var normalizedAvatarUrl = NormalizeOptionalValue(request.AvatarUrl);
            var requestedAvatarPublicId = NormalizeOptionalValue(request.AvatarPublicId);
            ValidateMediaOwnership(requestedAvatarPublicId, user.AvatarPublicId, currentUserId);
            var normalizedAvatarPublicId = normalizedAvatarUrl is null
                ? null
                : requestedAvatarPublicId ?? user.AvatarPublicId;

            var normalizedCoverUrl = NormalizeOptionalValue(request.CoverUrl);
            var requestedCoverPublicId = NormalizeOptionalValue(request.CoverPublicId);
            ValidateMediaOwnership(requestedCoverPublicId, user.CoverPublicId, currentUserId);
            var normalizedCoverPublicId = normalizedCoverUrl is null
                ? null
                : requestedCoverPublicId ?? user.CoverPublicId;

            user.FullName = request.FullName.Trim();
            user.Bio = NormalizeOptionalValue(request.Bio);
            user.AvatarUrl = normalizedAvatarUrl;
            user.AvatarPublicId = normalizedAvatarPublicId;
            user.CoverUrl = normalizedCoverUrl;
            user.CoverPublicId = normalizedCoverPublicId;

            _userRepository.Update(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await TryDeleteReplacedAssetAsync(currentUserId, oldAvatarPublicId, normalizedAvatarPublicId, cancellationToken);
            await TryDeleteReplacedAssetAsync(currentUserId, oldCoverPublicId, normalizedCoverPublicId, cancellationToken);

            var friendsCount = await _friendshipRepository.GetFriendsCountAsync(currentUserId, cancellationToken);

            return new UserProfileResponse
            {
                Id = user.Id,
                Username = user.Username,
                FullName = user.FullName,
                AvatarUrl = user.AvatarUrl,
                CoverUrl = user.CoverUrl,
                Bio = user.Bio,
                IsOnline = user.IsOnline,
                LastSeen = user.LastSeen,
                FriendsCount = friendsCount,
                MutualFriendsCount = 0,
                RelationshipStatus = RelationshipStatus.Self,
                FriendshipId = null
            };
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<UserSearchItemResponse>> SearchUsersAsync(
            Guid currentUserId,
            string? query,
            int limit = 20,
            CancellationToken cancellationToken = default)
        {
            var trimmedQuery = query?.Trim() ?? string.Empty;
            if (trimmedQuery.Length < 2)
            {
                return Array.Empty<UserSearchItemResponse>();
            }

            var clampedLimit = Math.Clamp(limit, 1, 50);
            var users = await _userRepository.SearchUsersAsync(
                currentUserId,
                trimmedQuery,
                clampedLimit,
                cancellationToken);

            if (users.Count == 0)
            {
                return Array.Empty<UserSearchItemResponse>();
            }

            var targetIds = users.Select(u => u.Id).ToList();
            var friendships = await _friendshipRepository.GetBetweenUserAndTargetsAsync(
                currentUserId,
                targetIds,
                cancellationToken);

            var friendshipByUserId = friendships.ToDictionary(
                f => f.RequesterId == currentUserId ? f.AddresseeId : f.RequesterId);

            var mutualCounts = await _friendshipRepository.GetMutualFriendCountsAsync(
                currentUserId,
                targetIds,
                cancellationToken);

            return users.Select(u =>
            {
                friendshipByUserId.TryGetValue(u.Id, out var friendship);
                var (status, friendshipId) = RelationshipStatusHelper.Resolve(currentUserId, u.Id, friendship);

                return new UserSearchItemResponse
                {
                    Id = u.Id,
                    Username = u.Username,
                    FullName = u.FullName,
                    AvatarUrl = u.AvatarUrl,
                    Bio = u.Bio,
                    IsOnline = u.IsOnline,
                    RelationshipStatus = status,
                    FriendshipId = friendshipId,
                    MutualFriendsCount = mutualCounts.GetValueOrDefault(u.Id, 0)
                };
            }).ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<FriendItemResponse>> GetUserFriendsAsync(
            Guid currentUserId,
            Guid targetUserId,
            CancellationToken cancellationToken = default)
        {
            var targetUser = await _userRepository.GetByIdAsync(targetUserId, cancellationToken);
            if (targetUser is null)
            {
                throw new AppException("User not found.", 404);
            }

            if (currentUserId != targetUserId)
            {
                var relationship = await _friendshipRepository.GetBetweenUsersAsync(
                    currentUserId,
                    targetUserId,
                    cancellationToken);

                if (relationship is not null && relationship.Status == FriendshipStatus.Blocked)
                {
                    throw new AppException("User not found.", 404);
                }
            }

            var friendships = await _friendshipRepository.GetAcceptedFriendshipsAsync(
                targetUserId,
                searchQuery: null,
                cancellationToken);

            if (friendships.Count == 0)
            {
                return Array.Empty<FriendItemResponse>();
            }

            var friendUsers = friendships
                .Select(f => new
                {
                    User = f.RequesterId == targetUserId ? f.Addressee : f.Requester,
                    f.UpdatedAt
                })
                .ToList();

            var friendIds = friendUsers.Select(x => x.User.Id).ToList();
            var mutualCounts = await _friendshipRepository.GetMutualFriendCountsAsync(
                currentUserId,
                friendIds,
                cancellationToken);

            return friendUsers.Select(x => new FriendItemResponse
            {
                Id = x.User.Id,
                Username = x.User.Username,
                FullName = x.User.FullName,
                AvatarUrl = x.User.AvatarUrl,
                Bio = x.User.Bio,
                IsOnline = x.User.IsOnline,
                LastSeen = x.User.LastSeen,
                MutualFriendsCount = x.User.Id == currentUserId ? 0 : mutualCounts.GetValueOrDefault(x.User.Id, 0),
                FriendsSince = x.UpdatedAt
            }).ToList();
        }

        private static string? NormalizeOptionalValue(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static void ValidateMediaOwnership(
            string? requestedPublicId,
            string? currentPublicId,
            Guid currentUserId)
        {
            if (requestedPublicId is null
                || string.Equals(requestedPublicId, currentPublicId, StringComparison.Ordinal))
            {
                return;
            }

            if (!IsAssetOwnedByUser(requestedPublicId, currentUserId))
            {
                throw new AppException("You do not have permission to reference this media asset.", 403);
            }
        }

        private static bool IsAssetOwnedByUser(string publicId, Guid userId)
        {
            if (publicId.Contains("..", StringComparison.Ordinal))
            {
                return false;
            }

            return publicId.Contains($"/{userId:N}/", StringComparison.OrdinalIgnoreCase);
        }

        private async Task TryDeleteReplacedAssetAsync(
            Guid currentUserId,
            string? oldPublicId,
            string? newPublicId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(oldPublicId)
                || string.Equals(oldPublicId, newPublicId, StringComparison.Ordinal)
                || !IsAssetOwnedByUser(oldPublicId, currentUserId))
            {
                return;
            }

            try
            {
                await _fileStorageService.DeleteAsync(oldPublicId, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete replaced media asset with PublicId {PublicId}.", oldPublicId);
            }
        }
    }
}
