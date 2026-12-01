using BoxChatter.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit tests for <see cref="LocalFileStorageService"/> covering scoped folders and path traversal protection.
    /// </summary>
    public sealed class LocalFileStorageServiceTests : IDisposable
    {
        private readonly string _tempBaseDir;
        private readonly string _uploadsRoot;
        private readonly string _siblingDir;

        public LocalFileStorageServiceTests()
        {
            _tempBaseDir = Path.Combine(Path.GetTempPath(), $"boxchatter_storage_test_{Guid.NewGuid():N}");
            _uploadsRoot = Path.Combine(_tempBaseDir, "uploads");
            _siblingDir = Path.Combine(_tempBaseDir, "uploads_secret");
            Directory.CreateDirectory(_uploadsRoot);
            Directory.CreateDirectory(_siblingDir);
        }

        [Fact]
        public async Task DeleteAsync_WithTraversalIntoSiblingPrefixedDirectory_DoesNotDeleteSiblingFile()
        {
            // Arrange
            var secretFile = Path.Combine(_siblingDir, "keep.txt");
            await File.WriteAllTextAsync(secretFile, "sensitive");
            var sut = new LocalFileStorageService(_uploadsRoot, NullLogger<LocalFileStorageService>.Instance);

            // Act
            await sut.DeleteAsync("local:../uploads_secret/keep.txt");

            // Assert
            File.Exists(secretFile).Should().BeTrue();
        }

        [Fact]
        public async Task UploadImageAsync_WithUserScopedFolder_PreservesOwnerSubfolderInUrlAndPublicId()
        {
            // Arrange
            var ownerId = Guid.NewGuid();
            var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            await using var stream = new MemoryStream(pngBytes);
            var sut = new LocalFileStorageService(_uploadsRoot, NullLogger<LocalFileStorageService>.Instance);

            // Act
            var result = await sut.UploadImageAsync(stream, "avatar.png", $"avatars/{ownerId:N}");

            // Assert
            result.Url.Should().StartWith($"/uploads/avatars/{ownerId:N}/");
            result.PublicId.Should().StartWith($"local:avatars/{ownerId:N}/");
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempBaseDir))
            {
                Directory.Delete(_tempBaseDir, recursive: true);
            }
        }
    }
}
