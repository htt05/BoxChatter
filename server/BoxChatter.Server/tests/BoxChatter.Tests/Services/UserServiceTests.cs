using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Services;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit tests for <see cref="UserService"/> covering profile visibility under blocks, profile updates, and search.
    /// </summary>
    public class UserServiceTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IFriendshipRepository> _friendshipRepositoryMock;
        private readonly Mock<IFileStorageService> _fileStorageServiceMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<ILogger<UserService>> _loggerMock;
        private readonly UserService _sut;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserServiceTests"/> class.
        /// </summary>
        public UserServiceTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _friendshipRepositoryMock = new Mock<IFriendshipRepository>();
            _fileStorageServiceMock = new Mock<IFileStorageService>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _loggerMock = new Mock<ILogger<UserService>>();

            _sut = new UserService(
                _userRepositoryMock.Object,
                _friendshipRepositoryMock.Object,
                _fileStorageServiceMock.Object,
                _unitOfWorkMock.Object,
                _loggerMock.Object);
        }

        [Fact]
        public async Task GetProfileAsync_WhenBlockedByTarget_ThrowsNotFound404()
        {
            // Arrange
            var viewerId = Guid.NewGuid();
            var targetId = Guid.NewGuid();

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User { Id = targetId, Username = "target", FullName = "Target User" });

            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(viewerId, targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Friendship
                {
                    Id = Guid.NewGuid(),
                    RequesterId = targetId,
                    AddresseeId = viewerId,
                    Status = FriendshipStatus.Blocked
                });

            // Act
            var act = () => _sut.GetProfileAsync(viewerId, targetId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 404);
        }

        [Fact]
        public async Task GetProfileAsync_WhenBlockedByMe_ReturnsReducedProfileWithBlockedByMeStatus()
        {
            // Arrange
            var viewerId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var friendshipId = Guid.NewGuid();

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User
                {
                    Id = targetId,
                    Username = "target",
                    FullName = "Target User",
                    Bio = "Secret Bio",
                    IsOnline = true
                });

            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(viewerId, targetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Friendship
                {
                    Id = friendshipId,
                    RequesterId = viewerId,
                    AddresseeId = targetId,
                    Status = FriendshipStatus.Blocked
                });

            // Act
            var result = await _sut.GetProfileAsync(viewerId, targetId);

            // Assert
            result.RelationshipStatus.Should().Be(RelationshipStatus.BlockedByMe);
            result.FriendshipId.Should().Be(friendshipId);
            result.Bio.Should().BeNull();
            result.FriendsCount.Should().Be(0);
            result.IsOnline.Should().BeFalse();
        }

        [Fact]
        public async Task UpdateProfileAsync_WhenAvatarReplaced_DeletesOldAssetAndSavesUser()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var oldPublicId = $"boxchatter/avatars/{userId:N}/old";
            var newPublicId = $"boxchatter/avatars/{userId:N}/new";
            var user = new User
            {
                Id = userId,
                Username = "john",
                FullName = "John",
                AvatarUrl = "https://example.com/old.jpg",
                AvatarPublicId = oldPublicId
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _friendshipRepositoryMock
                .Setup(r => r.GetFriendsCountAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(3);

            var request = new UpdateProfileRequest
            {
                FullName = "  John Doe  ",
                Bio = "  Hello world  ",
                AvatarUrl = "https://example.com/new.jpg",
                AvatarPublicId = newPublicId
            };

            // Act
            var result = await _sut.UpdateProfileAsync(userId, request);

            // Assert
            result.FullName.Should().Be("John Doe");
            result.Bio.Should().Be("Hello world");
            result.AvatarUrl.Should().Be("https://example.com/new.jpg");
            result.FriendsCount.Should().Be(3);

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _fileStorageServiceMock.Verify(
                s => s.DeleteAsync(oldPublicId, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task UpdateProfileAsync_WithOtherUsersMediaPublicId_ThrowsForbidden403()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var victimId = Guid.NewGuid();
            var user = new User
            {
                Id = userId,
                Username = "attacker",
                FullName = "Attacker"
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            var request = new UpdateProfileRequest
            {
                FullName = "Attacker",
                AvatarUrl = "https://example.com/victim.jpg",
                AvatarPublicId = $"local:avatars/{victimId:N}/victim-file.jpg"
            };

            // Act
            var act = () => _sut.UpdateProfileAsync(userId, request);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 403);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _fileStorageServiceMock.Verify(
                s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task SearchUsersAsync_WithShortQueryUnder2Chars_ReturnsEmptyList()
        {
            // Arrange
            var viewerId = Guid.NewGuid();

            // Act
            var result = await _sut.SearchUsersAsync(viewerId, " a ");

            // Assert
            result.Should().BeEmpty();
            _userRepositoryMock.Verify(
                r => r.SearchUsersAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task SearchUsersAsync_WithValidQuery_ResolvesRelationshipsAndMutualCounts()
        {
            // Arrange
            var viewerId = Guid.NewGuid();
            var friendId = Guid.NewGuid();
            var strangerId = Guid.NewGuid();

            _userRepositoryMock
                .Setup(r => r.SearchUsersAsync(viewerId, "an", 20, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<User>
                {
                    new() { Id = friendId, Username = "anh_nguyen", FullName = "Anh Nguyen", IsOnline = true },
                    new() { Id = strangerId, Username = "an_tran", FullName = "An Tran", IsOnline = false }
                });

            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUserAndTargetsAsync(
                    viewerId,
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Friendship>
                {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        RequesterId = friendId,
                        AddresseeId = viewerId,
                        Status = FriendshipStatus.Accepted
                    }
                });

            _friendshipRepositoryMock
                .Setup(r => r.GetMutualFriendCountsAsync(
                    viewerId,
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, int>
                {
                    [friendId] = 5,
                    [strangerId] = 2
                });

            // Act
            var results = await _sut.SearchUsersAsync(viewerId, " an ", 20);

            // Assert
            results.Should().HaveCount(2);
            results[0].RelationshipStatus.Should().Be(RelationshipStatus.Friends);
            results[0].MutualFriendsCount.Should().Be(5);
            results[1].RelationshipStatus.Should().Be(RelationshipStatus.None);
            results[1].MutualFriendsCount.Should().Be(2);
        }
    }
}
