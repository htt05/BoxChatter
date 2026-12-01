using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Validators;
using BoxChatter.Domain.Enums;
using FluentAssertions;

namespace BoxChatter.Tests.Validators
{
    /// <summary>
    /// Unit tests for Phase 3 post and comment FluentValidation validators.
    /// </summary>
    public class PostValidatorsTests
    {
        private readonly CreatePostRequestValidator _createPostValidator = new();
        private readonly CreateCommentRequestValidator _createCommentValidator = new();

        [Fact]
        public async Task CreatePost_EmptyContentAndNoMedia_ShouldFailValidation()
        {
            // Arrange
            var request = new CreatePostRequest
            {
                Content = "   ",
                Privacy = PostPrivacy.Public,
                MediaItems = new List<PostMediaItemRequest>()
            };

            // Act
            var result = await _createPostValidator.ValidateAsync(request);

            // Assert
            result.IsValid.Should().BeFalse();
        }

        [Fact]
        public async Task CreatePost_MoreThan10MediaItems_ShouldFailValidation()
        {
            // Arrange
            var items = Enumerable.Range(0, 11)
                .Select(i => new PostMediaItemRequest
                {
                    Url = $"https://cdn.example.com/{i}.jpg",
                    MediaType = MediaType.Image,
                    SortOrder = i % 10
                })
                .ToList();

            var request = new CreatePostRequest
            {
                Content = "Too many images",
                MediaItems = items
            };

            // Act
            var result = await _createPostValidator.ValidateAsync(request);

            // Assert
            result.IsValid.Should().BeFalse();
        }

        [Fact]
        public async Task CreatePost_ContentExceeds5000Characters_ShouldFailValidation()
        {
            // Arrange
            var request = new CreatePostRequest
            {
                Content = new string('a', 5001),
                Privacy = PostPrivacy.Public
            };

            // Act
            var result = await _createPostValidator.ValidateAsync(request);

            // Assert
            result.IsValid.Should().BeFalse();
        }

        [Fact]
        public async Task CreateComment_WhitespaceOrTooLong_ShouldFailValidation()
        {
            // Arrange
            var emptyRequest = new CreateCommentRequest { Content = "   " };
            var longRequest = new CreateCommentRequest { Content = new string('x', 1001) };

            // Act
            var emptyResult = await _createCommentValidator.ValidateAsync(emptyRequest);
            var longResult = await _createCommentValidator.ValidateAsync(longRequest);

            // Assert
            emptyResult.IsValid.Should().BeFalse();
            longResult.IsValid.Should().BeFalse();
        }

        [Theory]
        [InlineData("javascript:alert(1)")]
        [InlineData("data:image/png;base64,iVBOR")]
        [InlineData("/uploads/posts/relative.jpg")]
        public async Task CreatePost_InvalidMediaUrlScheme_ShouldFailValidation(string invalidUrl)
        {
            // Arrange
            var request = new CreatePostRequest
            {
                Privacy = PostPrivacy.Public,
                MediaItems = new List<PostMediaItemRequest>
                {
                    new()
                    {
                        Url = invalidUrl,
                        PublicId = "local:posts/abc/1.jpg",
                        SortOrder = 0
                    }
                }
            };

            // Act
            var result = await _createPostValidator.ValidateAsync(request);

            // Assert
            result.IsValid.Should().BeFalse();
        }

        [Fact]
        public async Task CreatePost_MissingPublicId_ShouldFailValidation()
        {
            // Arrange
            var request = new CreatePostRequest
            {
                Privacy = PostPrivacy.Public,
                MediaItems = new List<PostMediaItemRequest>
                {
                    new()
                    {
                        Url = "https://res.cloudinary.com/demo/image/upload/boxchatter/posts/abc/1.jpg",
                        PublicId = null,
                        SortOrder = 0
                    }
                }
            };

            // Act
            var result = await _createPostValidator.ValidateAsync(request);

            // Assert
            result.IsValid.Should().BeFalse();
        }
    }
}
