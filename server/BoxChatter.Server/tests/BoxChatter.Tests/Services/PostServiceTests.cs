using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Services;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit tests for <see cref="PostService"/> validation, ownership, and visibility rules.
    /// </summary>
    public class PostServiceTests
    {
        private readonly Mock<IPostRepository> _postRepositoryMock = new();
        private readonly Mock<IUserRepository> _userRepositoryMock = new();
        private readonly Mock<IFriendshipRepository> _friendshipRepositoryMock = new();
        private readonly Mock<IFileStorageService> _fileStorageServiceMock = new();
        private readonly Mock<INotificationService> _notificationServiceMock = new();
        private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
        private readonly PostService _sut;

        /// <summary>
        /// Initializes a new instance of the <see cref="PostServiceTests"/> class.
        /// </summary>
        public PostServiceTests()
        {
            _sut = new PostService(
                _postRepositoryMock.Object,
                _userRepositoryMock.Object,
                _friendshipRepositoryMock.Object,
                _fileStorageServiceMock.Object,
                _notificationServiceMock.Object,
                _unitOfWorkMock.Object,
                NullLogger<PostService>.Instance);
        }

        [Fact]
        public async Task CreatePostAsync_EmptyContentAndNoMedia_ShouldThrow400AppException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var request = new CreatePostRequest
            {
                Content = "   ",
                Privacy = PostPrivacy.Public,
                MediaItems = new List<PostMediaItemRequest>()
            };

            // Act
            var act = () => _sut.CreatePostAsync(userId, request);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 400);
        }

        [Fact]
        public async Task CreatePostAsync_MoreThan10MediaItems_ShouldThrow400AppException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var request = new CreatePostRequest
            {
                Content = "Valid text",
                MediaItems = Enumerable.Range(0, 11)
                    .Select(i => new PostMediaItemRequest
                    {
                        Url = $"https://cdn.example.com/{i}.jpg",
                        PublicId = $"boxchatter/posts/{userId:N}/{i}",
                        SortOrder = i
                    })
                    .ToList()
            };

            // Act
            var act = () => _sut.CreatePostAsync(userId, request);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 400);
        }

        [Fact]
        public async Task UpdatePostAsync_MoreThan10MediaItems_ShouldThrow400AppException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var postId = Guid.NewGuid();
            _postRepositoryMock
                .Setup(r => r.GetByIdWithMediaAsync(postId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Post { Id = postId, UserId = userId, Content = "Original" });

            var request = new UpdatePostRequest
            {
                Content = "Too many images",
                MediaItems = Enumerable.Range(0, 11)
                    .Select(i => new PostMediaItemRequest
                    {
                        Url = $"https://cdn.example.com/{i}.jpg",
                        PublicId = $"boxchatter/posts/{userId:N}/{i}",
                        SortOrder = i
                    })
                    .ToList()
            };

            // Act
            var act = () => _sut.UpdatePostAsync(userId, postId, request);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 400);
        }

        [Fact]
        public async Task CreatePostAsync_MediaOwnedByAnotherUser_ShouldThrow403AppException()
        {
            // Arrange
            var currentUserId = Guid.NewGuid();
            var otherUserId = Guid.NewGuid();
            var request = new CreatePostRequest
            {
                Content = "Stealing someone else's asset",
                MediaItems = new List<PostMediaItemRequest>
                {
                    new()
                    {
                        Url = "https://cdn.example.com/other.jpg",
                        PublicId = $"boxchatter/posts/{otherUserId:N}/other",
                        SortOrder = 0
                    }
                }
            };

            // Act
            var act = () => _sut.CreatePostAsync(currentUserId, request);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 403);
        }

        [Fact]
        public async Task UpdatePostAsync_ByDifferentUser_ShouldThrow403AppException()
        {
            // Arrange
            var ownerId = Guid.NewGuid();
            var otherUserId = Guid.NewGuid();
            var postId = Guid.NewGuid();

            _postRepositoryMock
                .Setup(r => r.GetByIdWithMediaAsync(postId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Post { Id = postId, UserId = ownerId, Content = "Original" });

            var request = new UpdatePostRequest { Content = "Tampered", Privacy = PostPrivacy.Public };

            // Act
            var act = () => _sut.UpdatePostAsync(otherUserId, postId, request);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 403);
        }

        [Fact]
        public async Task DeletePostAsync_ByDifferentUser_ShouldThrow403AppException()
        {
            // Arrange
            var ownerId = Guid.NewGuid();
            var otherUserId = Guid.NewGuid();
            var postId = Guid.NewGuid();

            _postRepositoryMock
                .Setup(r => r.GetByIdWithMediaAsync(postId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Post { Id = postId, UserId = ownerId, Content = "Original" });

            // Act
            var act = () => _sut.DeletePostAsync(otherUserId, postId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 403);
        }

        [Fact]
        public async Task GetPostByIdAsync_BlockedRelationship_ShouldThrow404AppException()
        {
            // Arrange
            var viewerId = Guid.NewGuid();
            var authorId = Guid.NewGuid();
            var postId = Guid.NewGuid();

            _postRepositoryMock
                .Setup(r => r.GetPostResponseByIdAsync(postId, viewerId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PostResponse
                {
                    Id = postId,
                    Author = new PostAuthorResponse { Id = authorId },
                    Privacy = PostPrivacy.Public
                });

            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(viewerId, authorId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Friendship
                {
                    RequesterId = authorId,
                    AddresseeId = viewerId,
                    Status = FriendshipStatus.Blocked
                });

            // Act
            var act = () => _sut.GetPostByIdAsync(viewerId, postId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 404);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreatePostAsync_MissingMediaPublicId_ShouldThrow400AppException(string? publicId)
        {
            // Arrange
            var userId = Guid.NewGuid();
            var request = new CreatePostRequest
            {
                Privacy = PostPrivacy.Public,
                MediaItems = new List<PostMediaItemRequest>
                {
                    new()
                    {
                        Url = $"http://localhost:5000/uploads/posts/{userId:N}/img.jpg",
                        PublicId = publicId,
                        SortOrder = 0
                    }
                }
            };

            // Act
            var act = () => _sut.CreatePostAsync(userId, request);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 400);
        }

        [Fact]
        public async Task CreatePostAsync_UntrustedExternalMediaUrl_ShouldThrow403AppException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var request = new CreatePostRequest
            {
                Privacy = PostPrivacy.Public,
                MediaItems = new List<PostMediaItemRequest>
                {
                    new()
                    {
                        Url = "https://evil.example.com/tracker.png",
                        PublicId = $"local:posts/{userId:N}/img.png",
                        SortOrder = 0
                    }
                }
            };

            // Act
            var act = () => _sut.CreatePostAsync(userId, request);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 403);
        }

        [Theory]
        [InlineData(PostPrivacy.Friends)]
        [InlineData(PostPrivacy.OnlyMe)]
        public async Task GetPostByIdAsync_StrangerAccessingRestrictedPost_ShouldThrow403AppException(PostPrivacy privacy)
        {
            // Arrange
            var strangerId = Guid.NewGuid();
            var authorId = Guid.NewGuid();
            var postId = Guid.NewGuid();

            _postRepositoryMock
                .Setup(r => r.GetPostResponseByIdAsync(postId, strangerId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PostResponse
                {
                    Id = postId,
                    Author = new PostAuthorResponse { Id = authorId },
                    Privacy = privacy
                });

            _friendshipRepositoryMock
                .Setup(r => r.GetBetweenUsersAsync(strangerId, authorId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Friendship?)null);

            // Act
            var act = () => _sut.GetPostByIdAsync(strangerId, postId);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 403);
        }

        [Fact]
        public async Task ToggleLikeAsync_WhenLiked_ShouldTriggerLikeNotification()
        {
            // Arrange
            var postOwnerId = Guid.NewGuid();
            var likerId = Guid.NewGuid();
            var postId = Guid.NewGuid();

            _postRepositoryMock
                .Setup(r => r.GetByIdAsync(postId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Post { Id = postId, UserId = postOwnerId, Privacy = PostPrivacy.Public });
            _postRepositoryMock
                .Setup(r => r.ToggleLikeAsync(postId, likerId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PostLikeResponse { IsLiked = true, LikesCount = 1 });

            // Act
            var result = await _sut.ToggleLikeAsync(likerId, postId);

            // Assert
            result.IsLiked.Should().BeTrue();
            _notificationServiceMock.Verify(
                n => n.CreateAndNotifyAsync(
                    postOwnerId,
                    likerId,
                    NotificationType.Like,
                    postId,
                    null,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task ToggleLikeAsync_WhenUnliked_ShouldNotTriggerNotification()
        {
            // Arrange
            var postOwnerId = Guid.NewGuid();
            var likerId = Guid.NewGuid();
            var postId = Guid.NewGuid();

            _postRepositoryMock
                .Setup(r => r.GetByIdAsync(postId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Post { Id = postId, UserId = postOwnerId, Privacy = PostPrivacy.Public });
            _postRepositoryMock
                .Setup(r => r.ToggleLikeAsync(postId, likerId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PostLikeResponse { IsLiked = false, LikesCount = 0 });

            // Act
            var result = await _sut.ToggleLikeAsync(likerId, postId);

            // Assert
            result.IsLiked.Should().BeFalse();
            _notificationServiceMock.Verify(
                n => n.CreateAndNotifyAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<NotificationType>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }
    }
}
