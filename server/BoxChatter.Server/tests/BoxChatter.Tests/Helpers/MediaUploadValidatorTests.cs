using System.Text;
using BoxChatter.Application.Helpers;
using BoxChatter.Domain.Exceptions;
using FluentAssertions;

namespace BoxChatter.Tests.Helpers
{
    /// <summary>
    /// Unit tests for <see cref="MediaUploadValidator"/> covering file extensions, size limits, and magic-byte verification.
    /// </summary>
    public class MediaUploadValidatorTests
    {
        [Fact]
        public void ValidateAndResolve_WithValidJpegUnder5Mb_ReturnsValidatedMetadata()
        {
            // Arrange
            var jpegBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
            using var stream = new MemoryStream(jpegBytes);

            // Act
            var result = MediaUploadValidator.ValidateAndResolve(
                stream,
                "avatar.jpg",
                jpegBytes.Length,
                "avatar");

            // Assert
            result.Folder.Should().Be("avatars");
            result.Extension.Should().Be(".jpg");
            result.IsImage.Should().BeTrue();
            stream.Position.Should().Be(0);
        }

        [Fact]
        public void ValidateAndResolve_WithValidPngUnder5Mb_ReturnsValidatedMetadata()
        {
            // Arrange
            var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00 };
            using var stream = new MemoryStream(pngBytes);

            // Act
            var result = MediaUploadValidator.ValidateAndResolve(
                stream,
                "cover.png",
                pngBytes.Length,
                "cover");

            // Assert
            result.Folder.Should().Be("covers");
            result.Extension.Should().Be(".png");
            result.IsImage.Should().BeTrue();
        }

        [Fact]
        public void ValidateAndResolve_WithPostImageBetween5MbAnd10Mb_ReturnsValidatedMetadata()
        {
            // Arrange
            var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00 };
            using var stream = new MemoryStream(pngBytes);
            var eightMbSize = 8L * 1024 * 1024;

            // Act
            var result = MediaUploadValidator.ValidateAndResolve(
                stream,
                "post-photo.png",
                eightMbSize,
                "post");

            // Assert
            result.Folder.Should().Be("posts");
            result.Extension.Should().Be(".png");
            result.IsImage.Should().BeTrue();
        }

        [Fact]
        public void ValidateAndResolve_WhenImageExceeds10Mb_ThrowsBadRequestAppException()
        {
            // Arrange
            var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            using var stream = new MemoryStream(pngBytes);
            var overLimitSize = MediaUploadValidator.MaxImageBytes + 1;

            // Act
            var act = () => MediaUploadValidator.ValidateAndResolve(
                stream,
                "big-photo.png",
                overLimitSize,
                "avatar");

            // Assert
            act.Should().Throw<AppException>()
                .Which.StatusCode.Should().Be(400);
        }

        [Fact]
        public void ValidateAndResolve_WhenExeHeaderDisguisedAsPng_ThrowsBadRequestAppException()
        {
            // Arrange (DOS/PE header bytes 0x4D 0x5A disguised with .png extension)
            var fakePngBytes = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00 };
            using var stream = new MemoryStream(fakePngBytes);

            // Act
            var act = () => MediaUploadValidator.ValidateAndResolve(
                stream,
                "renamed-binary.png",
                fakePngBytes.Length,
                "post");

            // Assert
            act.Should().Throw<AppException>()
                .Where(ex => ex.StatusCode == 400 && ex.Message.Contains("signature"));
        }

        [Fact]
        public void ValidateAndResolve_WhenPlainTextDisguisedAsJpg_ThrowsBadRequestAppException()
        {
            // Arrange
            var textBytes = Encoding.UTF8.GetBytes("not a valid jpeg binary stream");
            using var stream = new MemoryStream(textBytes);

            // Act
            var act = () => MediaUploadValidator.ValidateAndResolve(
                stream,
                "fake-image.jpg",
                textBytes.Length,
                "avatar");

            // Assert
            act.Should().Throw<AppException>()
                .Which.StatusCode.Should().Be(400);
        }

        [Fact]
        public void ValidateAndResolve_WithInvalidCategory_ThrowsBadRequestAppException()
        {
            // Arrange
            var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            using var stream = new MemoryStream(pngBytes);

            // Act
            var act = () => MediaUploadValidator.ValidateAndResolve(
                stream,
                "photo.png",
                pngBytes.Length,
                "unknown");

            // Assert
            act.Should().Throw<AppException>()
                .Which.StatusCode.Should().Be(400);
        }

        [Fact]
        public void ValidateAndResolve_WithValidPdfForChatUnder10Mb_Succeeds()
        {
            // Arrange
            var pdfBytes = Encoding.ASCII.GetBytes("%PDF-1.7\n");
            using var stream = new MemoryStream(pdfBytes);

            // Act
            var result = MediaUploadValidator.ValidateAndResolve(
                stream,
                "document.pdf",
                6 * 1024 * 1024,
                "chat");

            // Assert
            result.Folder.Should().Be("chat");
            result.Extension.Should().Be(".pdf");
            result.IsImage.Should().BeFalse();
        }
    }
}
