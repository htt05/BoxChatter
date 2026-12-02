using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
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
    /// Unit tests for <see cref="CommentService"/> covering 2-level reply flattening and delete authorization.
    /// </summary>
    public class CommentServiceTests
    {
        private readonly Mock<ICommentRepository> _commentRepositoryMock = new();
        private readonly Mock<IPostRepository> _postRepositoryMock = new();
        private readonly Mock<IFriendshipRepository> _friendshipRepositoryMock = new();
        private readonly Mock<INotificationService> _notificationServiceMock = new();
        private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
        private readonly CommentService _sut;

        /// <summary>
        /// Initializes a new instance of the <see cref="CommentServiceTests"/> class.
        /// </summary>
        public CommentServiceTests()
        {
            _sut = new CommentService(
                _commentRepositoryMock.Object,
                _postRepositoryMock.Object,
                _friendshipRepositoryMock.Object,
                _notificationServiceMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task CreateCommentAsync_ReplyToReply_ShouldFlattenToRootParentComment()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var postId = Guid.NewGuid();
            var rootCommentId = Guid.NewGuid();
            var level2ReplyId = Guid.NewGuid();

            _postRepositoryMock
                .Setup(r => r.GetByIdAsync(postId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Post { Id = postId, UserId = userId, Privacy = PostPrivacy.Public });

            _commentRepositoryMock
                .Setup(r => r.GetByIdAsync(level2ReplyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Comment
                {
                    Id = level2ReplyId,
                    PostId = postId,
                    ParentCommentId = rootCommentId,
                    Content = "Level 2 reply"
                });

            Comment? capturedComment = null;
            _commentRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()))
                .Callback<Comment, CancellationToken>((c, _) => capturedComment = c)
                .Returns(Task.CompletedTask);

            _commentRepositoryMock
                .Setup(r => r.GetCommentResponseByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid id, CancellationToken _) => new CommentResponse
                {
                    Id = id,
                    PostId = postId,
                    ParentCommentId = rootCommentId,
                    Content = "Level 3 flattened"
                });

            var request = new CreateCommentRequest
            {
                Content = "Level 3 flattened",
                ParentCommentId = level2ReplyId
            };

            // Act
            var result = await _sut.CreateCommentAsync(userId, postId, request);

            // Assert
            capturedComment.Should().NotBeNull();
            capturedComment!.ParentCommentId.Should().Be(rootCommentId);
            result.ParentCommentId.Should().Be(rootCommentId);
        }

        [Fact]
        public async Task DeleteCommentAsync_PostOwnerDeletesAnotherUsersComment_ShouldSucceed()
        {
            // Arrange
            var postOwnerId = Guid.NewGuid();
            var commentAuthorId = Guid.NewGuid();
            var postId = Guid.NewGuid();
            var commentId = Guid.NewGuid();

            var comment = new Comment
            {
                Id = commentId,
                PostId = postId,
                UserId = commentAuthorId,
                ParentCommentId = null,
                Content = "Some comment",
                Post = new Post { Id = postId, UserId = postOwnerId }
            };

            _commentRepositoryMock
                .Setup(r => r.GetByIdWithPostAsync(commentId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(comment);

            // Act
            await _sut.DeleteCommentAsync(postOwnerId, commentId);

            // Assert
            comment.IsDeleted.Should().BeTrue();
            comment.DeletedAt.Should().NotBeNull();
            _commentRepositoryMock.Verify(
                r => r.SoftDeleteRepliesAsync(commentId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
                Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteCommentAsync_StrangerDeletesComment_ShouldThrow403AppException()
        {
            // Arrange
            var postOwnerId = Guid.NewGuid();
            var commentAuthorId = Guid.NewGuid();
            var strangerId = Guid.NewGuid();
            var postId = Guid.NewGuid();
            var commentId = Guid.NewGuid();

            _commentRepositoryMock
                .Setup(r => r.GetByIdWithPostAsync(commentId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Comment
                {
                    Id = commentId,
                    PostId = postId,
                    UserId = commentAuthorId,
                    Post = new Post { Id = postId, UserId = postOwnerId }
                });

            // Act
            var act = () => _sut.DeleteCommentAsync(strangerId, commentId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 403);
        }

        [Fact]
        public async Task CreateCommentAsync_ReplyByCToBsCommentOnAsPost_ShouldNotifyBWithCommentReplyAndAWithComment()
        {
            // Arrange
            var userA = Guid.NewGuid();
            var userB = Guid.NewGuid();
            var userC = Guid.NewGuid();
            var postId = Guid.NewGuid();
            var rootCommentId = Guid.NewGuid();

            _postRepositoryMock
                .Setup(r => r.GetByIdAsync(postId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Post { Id = postId, UserId = userA, Privacy = PostPrivacy.Public });

            _commentRepositoryMock
                .Setup(r => r.GetByIdAsync(rootCommentId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Comment
                {
                    Id = rootCommentId,
                    PostId = postId,
                    UserId = userB,
                    ParentCommentId = null,
                    Content = "Root comment by B"
                });

            _commentRepositoryMock
                .Setup(r => r.GetCommentResponseByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid id, CancellationToken _) => new CommentResponse
                {
                    Id = id,
                    PostId = postId,
                    ParentCommentId = rootCommentId,
                    Content = "Reply by C"
                });

            var request = new CreateCommentRequest
            {
                Content = "Reply by C",
                ParentCommentId = rootCommentId
            };

            // Act
            var created = await _sut.CreateCommentAsync(userC, postId, request);

            // Assert
            _notificationServiceMock.Verify(
                n => n.CreateAndNotifyAsync(
                    userB,
                    userC,
                    NotificationType.CommentReply,
                    postId,
                    created.Id,
                    It.IsAny<CancellationToken>()),
                Times.Once);

            _notificationServiceMock.Verify(
                n => n.CreateAndNotifyAsync(
                    userA,
                    userC,
                    NotificationType.Comment,
                    postId,
                    created.Id,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}
