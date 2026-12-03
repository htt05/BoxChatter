using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Services;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using FluentAssertions;
using Moq;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit tests for <see cref="FriendService"/> covering the full friendship state machine and block rules.
    /// </summary>
    public class FriendServiceTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IFriendshipRepository> _friendshipRepositoryMock;
        private readonly Mock<IPresenceTracker> _presenceTrackerMock;
        private readonly Mock<INotificationService> _notificationServiceMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly FriendService _sut;

        /// <summary>
        /// Initializes a new instance of the <see cref="FriendServiceTests"/> class.
        /// </summary>
        public FriendServiceTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _friendshipRepositoryMock = new Mock<IFriendshipRepository>();
            _presenceTrackerMock = new Mock<IPresenceTracker>();
            _notificationServiceMock = new Mock<INotificationService>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _presenceTrackerMock
                .Setup(p => p.GetOnlineUsers(It.IsAny<IEnumerable<Guid>>()))
                .Returns(Array.Empty<Guid>());

            _friendshipRepositoryMock
                .Setup(r => r.GetMutualFriendCountsAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, int>());

            _sut = new FriendService(
                _userRepositoryMock.Object,
                _friendshipRepositoryMock.Object,
                _presenceTrackerMock.Object,
                _notificationServiceMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task SendRequestAsync_ToSelf_ThrowsBadRequest400()
        {
            // Arrange
            var userId = Guid.NewGuid();

            // Act
            var act = () => _sut.SendRequestAsync(userId, userId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 400);
        }

        [Fact]
        public async Task SendRequestAsync_WhenNoExistingRelationship_CreatesPendingFriendship()
        {
            // Arrange
            var requesterId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var targetUser = new User { Id = targetId, Username = "alice", FullName = "Alice" };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);
            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(requesterId, targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Friendship?)null);

            // Act
            var result = await _sut.SendRequestAsync(requesterId, targetId);

            // Assert
            result.UserId.Should().Be(targetId);
            result.Username.Should().Be("alice");
            _friendshipRepositoryMock.Verify(
                r => r.AddAsync(
                    It.Is<Friendship>(f =>
                        f.RequesterId == requesterId &&
                        f.AddresseeId == targetId &&
                        f.Status == FriendshipStatus.Pending),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationServiceMock.Verify(
                n => n.CreateAndNotifyAsync(
                    targetId,
                    requesterId,
                    NotificationType.FriendRequest,
                    requesterId,
                    null,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task SendRequestAsync_WhenBlocked_ThrowsConflict409()
        {
            // Arrange
            var requesterId = Guid.NewGuid();
            var targetId = Guid.NewGuid();

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User { Id = targetId, Username = "bob", FullName = "Bob" });
            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(requesterId, targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Friendship
                {
                    Id = Guid.NewGuid(),
                    RequesterId = targetId,
                    AddresseeId = requesterId,
                    Status = FriendshipStatus.Blocked
                });

            // Act
            var act = () => _sut.SendRequestAsync(requesterId, targetId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 409);
        }

        [Fact]
        public async Task CancelRequestAsync_ByRequesterWhenPending_RemovesRecord()
        {
            // Arrange
            var requesterId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var pending = new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = requesterId,
                AddresseeId = targetId,
                Status = FriendshipStatus.Pending
            };

            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(requesterId, targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(pending);

            // Act
            await _sut.CancelRequestAsync(requesterId, targetId);

            // Assert
            _friendshipRepositoryMock.Verify(r => r.Remove(pending), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationServiceMock.Verify(
                n => n.RemoveFriendRequestNotificationAsync(targetId, requesterId, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task AcceptRequestAsync_ByThirdParty_ThrowsForbidden403()
        {
            // Arrange
            var requesterId = Guid.NewGuid();
            var addresseeId = Guid.NewGuid();
            var thirdPartyId = Guid.NewGuid();
            var requestId = Guid.NewGuid();

            _friendshipRepositoryMock
                .Setup(r => r.GetByIdAsync(requestId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Friendship
                {
                    Id = requestId,
                    RequesterId = requesterId,
                    AddresseeId = addresseeId,
                    Status = FriendshipStatus.Pending
                });

            // Act
            var act = () => _sut.AcceptRequestAsync(thirdPartyId, requestId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 403);
        }

        [Fact]
        public async Task AcceptRequestAsync_ByAddressee_TransitionsStatusToAccepted()
        {
            // Arrange
            var requesterId = Guid.NewGuid();
            var addresseeId = Guid.NewGuid();
            var requestId = Guid.NewGuid();
            var pending = new Friendship
            {
                Id = requestId,
                RequesterId = requesterId,
                AddresseeId = addresseeId,
                Status = FriendshipStatus.Pending
            };

            _friendshipRepositoryMock
                .Setup(r => r.GetByIdAsync(requestId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(pending);

            // Act
            await _sut.AcceptRequestAsync(addresseeId, requestId);

            // Assert
            pending.Status.Should().Be(FriendshipStatus.Accepted);
            _friendshipRepositoryMock.Verify(r => r.Update(pending), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationServiceMock.Verify(
                n => n.CreateAndNotifyAsync(
                    requesterId,
                    addresseeId,
                    NotificationType.FriendAccepted,
                    addresseeId,
                    null,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task DeclineRequestAsync_ByAddressee_RemovesRecord()
        {
            // Arrange
            var addresseeId = Guid.NewGuid();
            var requestId = Guid.NewGuid();
            var pending = new Friendship
            {
                Id = requestId,
                RequesterId = Guid.NewGuid(),
                AddresseeId = addresseeId,
                Status = FriendshipStatus.Pending
            };

            _friendshipRepositoryMock
                .Setup(r => r.GetByIdAsync(requestId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(pending);

            // Act
            await _sut.DeclineRequestAsync(addresseeId, requestId);

            // Assert
            _friendshipRepositoryMock.Verify(r => r.Remove(pending), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UnfriendAsync_WhenAcceptedFriendshipExists_RemovesRecord()
        {
            // Arrange
            var userA = Guid.NewGuid();
            var userB = Guid.NewGuid();
            var accepted = new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = userB,
                AddresseeId = userA,
                Status = FriendshipStatus.Accepted
            };

            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(userA, userB, It.IsAny<CancellationToken>()))
                .ReturnsAsync(accepted);

            // Act
            await _sut.UnfriendAsync(userA, userB);

            // Assert
            _friendshipRepositoryMock.Verify(r => r.Remove(accepted), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task BlockUserAsync_WhenAcceptedRelationshipExists_OverridesToBlockedWithBlockerAsRequester()
        {
            // Arrange
            var blockerId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var existing = new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = targetId,
                AddresseeId = blockerId,
                Status = FriendshipStatus.Accepted
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User { Id = targetId, Username = "target", FullName = "Target" });
            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(blockerId, targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existing);

            // Act
            await _sut.BlockUserAsync(blockerId, targetId);

            // Assert
            existing.RequesterId.Should().Be(blockerId);
            existing.AddresseeId.Should().Be(targetId);
            existing.Status.Should().Be(FriendshipStatus.Blocked);
            _friendshipRepositoryMock.Verify(r => r.Update(existing), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UnblockUserAsync_ByBlocker_RemovesBlockedRecord()
        {
            // Arrange
            var blockerId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var blocked = new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = blockerId,
                AddresseeId = targetId,
                Status = FriendshipStatus.Blocked
            };

            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(blockerId, targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(blocked);

            // Act
            await _sut.UnblockUserAsync(blockerId, targetId);

            // Assert
            _friendshipRepositoryMock.Verify(r => r.Remove(blocked), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UnblockUserAsync_ByBlockedTarget_ThrowsNotFound404()
        {
            // Arrange
            var blockerId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var blocked = new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = blockerId,
                AddresseeId = targetId,
                Status = FriendshipStatus.Blocked
            };

            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(targetId, blockerId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(blocked);

            // Act
            var act = () => _sut.UnblockUserAsync(targetId, blockerId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 404);
        }

        [Fact]
        public async Task BlockUserAsync_WhenPendingRequestFromTargetExists_FlipsDirectionAndSetsBlocked()
        {
            // Arrange
            var currentUserId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var existing = new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = targetId,
                AddresseeId = currentUserId,
                Status = FriendshipStatus.Pending
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User { Id = targetId, Username = "bob", FullName = "Bob" });
            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(currentUserId, targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existing);

            // Act
            await _sut.BlockUserAsync(currentUserId, targetId);

            // Assert
            existing.RequesterId.Should().Be(currentUserId);
            existing.AddresseeId.Should().Be(targetId);
            existing.Status.Should().Be(FriendshipStatus.Blocked);
            _friendshipRepositoryMock.Verify(r => r.Update(existing), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task BlockUserAsync_WhenAlreadyBlockedByTarget_ThrowsNotFound404()
        {
            // Arrange
            var currentUserId = Guid.NewGuid();
            var targetId = Guid.NewGuid();

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User { Id = targetId, Username = "bob", FullName = "Bob" });
            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(currentUserId, targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Friendship
                {
                    Id = Guid.NewGuid(),
                    RequesterId = targetId,
                    AddresseeId = currentUserId,
                    Status = FriendshipStatus.Blocked
                });

            // Act
            var act = () => _sut.BlockUserAsync(currentUserId, targetId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 404);
        }

        [Fact]
        public async Task AcceptRequestAsync_WhenAlreadyAccepted_ThrowsConflict409()
        {
            // Arrange
            var addresseeId = Guid.NewGuid();
            var requestId = Guid.NewGuid();

            _friendshipRepositoryMock
                .Setup(r => r.GetByIdAsync(requestId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Friendship
                {
                    Id = requestId,
                    RequesterId = Guid.NewGuid(),
                    AddresseeId = addresseeId,
                    Status = FriendshipStatus.Accepted
                });

            // Act
            var act = () => _sut.AcceptRequestAsync(addresseeId, requestId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 409);
        }
    }
}
