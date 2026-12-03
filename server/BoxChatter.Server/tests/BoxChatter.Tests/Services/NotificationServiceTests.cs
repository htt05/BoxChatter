using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Services;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using FluentAssertions;
using Moq;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit tests for <see cref="NotificationService"/> covering self-notification suppression,
    /// Like anti-spam deduplication, CommentReply multi-recipient dispatch, and read authorization.
    /// </summary>
    public class NotificationServiceTests
    {
        private readonly Mock<INotificationRepository> _notificationRepositoryMock = new();
        private readonly Mock<INotificationNotifier> _notificationNotifierMock = new();
        private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
        private readonly NotificationService _sut;

        /// <summary>
        /// Initializes a new instance of the <see cref="NotificationServiceTests"/> class.
        /// </summary>
        public NotificationServiceTests()
        {
            _sut = new NotificationService(
                _notificationRepositoryMock.Object,
                _notificationNotifierMock.Object,
                _unitOfWorkMock.Object);
        }

        [Theory]
        [InlineData(NotificationType.Like)]
        [InlineData(NotificationType.Comment)]
        [InlineData(NotificationType.FriendRequest)]
        public async Task CreateAndNotifyAsync_WhenActorEqualsRecipient_ShouldSkipCreationAndSignalR(NotificationType type)
        {
            // Arrange
            var userId = Guid.NewGuid();
            var referenceId = Guid.NewGuid();

            // Act
            await _sut.CreateAndNotifyAsync(userId, userId, type, referenceId);

            // Assert
            _notificationRepositoryMock.Verify(
                r => r.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _unitOfWorkMock.Verify(
                u => u.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Never);
            _notificationNotifierMock.Verify(
                n => n.NotifyNotificationReceivedAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<NotificationResponse>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateAndNotifyAsync_RepeatedLikesWithin24Hours_ShouldUpsertTimestampWithoutCreatingDuplicate()
        {
            // Arrange
            var postOwnerId = Guid.NewGuid();
            var likerId = Guid.NewGuid();
            var postId = Guid.NewGuid();
            var existingId = Guid.NewGuid();
            var originalTime = DateTime.UtcNow.AddMinutes(-30);

            var existingNotification = new Notification
            {
                Id = existingId,
                RecipientId = postOwnerId,
                ActorId = likerId,
                Type = NotificationType.Like,
                ReferenceId = postId,
                IsRead = false,
                CreatedAt = originalTime
            };

            _notificationRepositoryMock
                .Setup(r => r.GetActiveLikeNotificationAsync(
                    postOwnerId,
                    likerId,
                    postId,
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingNotification);

            _notificationRepositoryMock
                .Setup(r => r.GetNotificationResponseByIdAsync(existingId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new NotificationResponse
                {
                    Id = existingId,
                    Type = NotificationType.Like,
                    ReferenceId = postId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow,
                    Actor = new NotificationActorResponse { Id = likerId, Username = "liker", FullName = "Liker" }
                });

            // Act
            await _sut.CreateAndNotifyAsync(postOwnerId, likerId, NotificationType.Like, postId);

            // Assert
            existingNotification.CreatedAt.Should().BeAfter(originalTime);
            _notificationRepositoryMock.Verify(
                r => r.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _notificationRepositoryMock.Verify(r => r.Update(existingNotification), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationNotifierMock.Verify(
                n => n.NotifyNotificationReceivedAsync(
                    postOwnerId,
                    It.Is<NotificationResponse>(dto => dto.Id == existingId),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateAndNotifyAsync_RepeatedLikeWhenAlreadyReadWithin24Hours_ShouldUpsertWithoutResendingSignalR()
        {
            // Arrange
            var postOwnerId = Guid.NewGuid();
            var likerId = Guid.NewGuid();
            var postId = Guid.NewGuid();
            var originalTime = DateTime.UtcNow.AddHours(-2);

            var existingReadNotification = new Notification
            {
                Id = Guid.NewGuid(),
                RecipientId = postOwnerId,
                ActorId = likerId,
                Type = NotificationType.Like,
                ReferenceId = postId,
                IsRead = true,
                CreatedAt = originalTime
            };

            _notificationRepositoryMock
                .Setup(r => r.GetActiveLikeNotificationAsync(
                    postOwnerId,
                    likerId,
                    postId,
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingReadNotification);

            // Act
            await _sut.CreateAndNotifyAsync(postOwnerId, likerId, NotificationType.Like, postId);

            // Assert
            existingReadNotification.CreatedAt.Should().BeAfter(originalTime);
            existingReadNotification.IsRead.Should().BeTrue();
            _notificationRepositoryMock.Verify(
                r => r.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _notificationNotifierMock.Verify(
                n => n.NotifyNotificationReceivedAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<NotificationResponse>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateAndNotifyAsync_NewCommentNotification_ShouldPersistAndPushToRecipient()
        {
            // Arrange
            var recipientId = Guid.NewGuid();
            var actorId = Guid.NewGuid();
            var postId = Guid.NewGuid();
            var commentId = Guid.NewGuid();

            Notification? captured = null;
            _notificationRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
                .Callback<Notification, CancellationToken>((n, _) => captured = n)
                .Returns(Task.CompletedTask);

            _notificationRepositoryMock
                .Setup(r => r.GetNotificationResponseByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid id, CancellationToken _) => new NotificationResponse
                {
                    Id = id,
                    Type = NotificationType.Comment,
                    ReferenceId = postId,
                    SecondaryReferenceId = commentId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow,
                    Actor = new NotificationActorResponse { Id = actorId, Username = "actor", FullName = "Actor" }
                });

            // Act
            await _sut.CreateAndNotifyAsync(recipientId, actorId, NotificationType.Comment, postId, commentId);

            // Assert
            captured.Should().NotBeNull();
            captured!.RecipientId.Should().Be(recipientId);
            captured.ActorId.Should().Be(actorId);
            captured.Type.Should().Be(NotificationType.Comment);
            captured.ReferenceId.Should().Be(postId);
            captured.SecondaryReferenceId.Should().Be(commentId);
            captured.IsRead.Should().BeFalse();

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationNotifierMock.Verify(
                n => n.NotifyNotificationReceivedAsync(
                    recipientId,
                    It.Is<NotificationResponse>(dto =>
                        dto.Type == NotificationType.Comment &&
                        dto.ReferenceId == postId &&
                        dto.SecondaryReferenceId == commentId),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task MarkAsReadAsync_OtherUsersNotification_ShouldThrow403AppException()
        {
            // Arrange
            var ownerId = Guid.NewGuid();
            var otherUserId = Guid.NewGuid();
            var notificationId = Guid.NewGuid();

            _notificationRepositoryMock
                .Setup(r => r.GetByIdAsync(notificationId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Notification
                {
                    Id = notificationId,
                    RecipientId = ownerId,
                    ActorId = Guid.NewGuid(),
                    Type = NotificationType.Like,
                    ReferenceId = Guid.NewGuid(),
                    IsRead = false
                });

            // Act
            var act = () => _sut.MarkAsReadAsync(otherUserId, notificationId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 403);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task MarkAsReadAsync_NonExistentNotification_ShouldThrow404AppException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var notificationId = Guid.NewGuid();

            _notificationRepositoryMock
                .Setup(r => r.GetByIdAsync(notificationId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Notification?)null);

            // Act
            var act = () => _sut.MarkAsReadAsync(userId, notificationId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 404);
        }

        [Fact]
        public async Task MarkAsReadAsync_OwnUnreadNotification_ShouldMarkReadAndReturnUpdatedCount()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var notificationId = Guid.NewGuid();
            var notification = new Notification
            {
                Id = notificationId,
                RecipientId = userId,
                ActorId = Guid.NewGuid(),
                Type = NotificationType.FriendRequest,
                ReferenceId = Guid.NewGuid(),
                IsRead = false
            };

            _notificationRepositoryMock
                .Setup(r => r.GetByIdAsync(notificationId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(notification);
            _notificationRepositoryMock
                .Setup(r => r.GetUnreadCountAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(4);

            // Act
            var result = await _sut.MarkAsReadAsync(userId, notificationId);

            // Assert
            notification.IsRead.Should().BeTrue();
            result.UnreadCount.Should().Be(4);
            _notificationRepositoryMock.Verify(r => r.Update(notification), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task MarkAllAsReadAsync_ShouldMarkAllReadAndReturnZero()
        {
            // Arrange
            var userId = Guid.NewGuid();

            // Act
            var result = await _sut.MarkAllAsReadAsync(userId);

            // Assert
            result.UnreadCount.Should().Be(0);
            _notificationRepositoryMock.Verify(
                r => r.MarkAllAsReadAsync(userId, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetNotificationsAsync_InvalidCursor_ShouldThrow400AppException()
        {
            // Arrange
            var userId = Guid.NewGuid();

            // Act
            var act = () => _sut.GetNotificationsAsync(userId, "not-a-valid-cursor", 20, false);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 400);
        }

        [Fact]
        public async Task RemoveFriendRequestNotificationAsync_WhenMatchingNotificationsExist_ShouldDeleteAndBroadcastRemoval()
        {
            // Arrange
            var recipientId = Guid.NewGuid();
            var actorId = Guid.NewGuid();
            var removedId = Guid.NewGuid();

            _notificationRepositoryMock
                .Setup(r => r.DeleteFriendRequestNotificationsAsync(recipientId, actorId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { removedId });
            _notificationRepositoryMock
                .Setup(r => r.GetUnreadCountAsync(recipientId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(2);

            // Act
            await _sut.RemoveFriendRequestNotificationAsync(recipientId, actorId);

            // Assert
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationNotifierMock.Verify(
                n => n.NotifyNotificationsRemovedAsync(
                    recipientId,
                    It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == removedId),
                    2,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}
