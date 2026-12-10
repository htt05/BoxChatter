using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using Microsoft.Extensions.Logging;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Stores uploaded media assets on the local file system under <c>wwwroot/uploads</c> as a development fallback.
    /// </summary>
    public class LocalFileStorageService : IFileStorageService
    {
        private const string LocalPublicIdPrefix = "local:";
        private readonly string _uploadsRootPath;
        private readonly ILogger<LocalFileStorageService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="LocalFileStorageService"/> class.
        /// </summary>
        /// <param name="uploadsRootPath">The absolute root directory for uploaded files (typically <c>wwwroot/uploads</c>).</param>
        /// <param name="logger">The logger instance.</param>
        public LocalFileStorageService(
            string uploadsRootPath,
            ILogger<LocalFileStorageService> logger)
        {
            _uploadsRootPath = uploadsRootPath;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<MediaUploadResult> UploadImageAsync(
            Stream fileStream,
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var extension = Path.GetExtension(fileName).Trim().ToLowerInvariant();
            var (width, height) = ImageDimensionReader.TryReadDimensions(fileStream, extension);
            var result = await SaveStreamAsync(fileStream, extension, folder, "image", cancellationToken);
            result.Width = width;
            result.Height = height;
            return result;
        }

        /// <inheritdoc />
        public async Task<MediaUploadResult> UploadFileAsync(
            Stream fileStream,
            string fileName,
            string contentType,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var extension = Path.GetExtension(fileName).Trim().ToLowerInvariant();
            return await SaveStreamAsync(fileStream, extension, folder, "file", cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteAsync(string publicId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(publicId) || !publicId.StartsWith(LocalPublicIdPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            var relativePath = publicId[LocalPublicIdPrefix.Length..]
                .Replace('/', Path.DirectorySeparatorChar)
                .TrimStart(Path.DirectorySeparatorChar);

            var rootFullPath = Path.GetFullPath(_uploadsRootPath);
            var rootWithSeparator = rootFullPath.EndsWith(Path.DirectorySeparatorChar)
                ? rootFullPath
                : rootFullPath + Path.DirectorySeparatorChar;
            var targetFullPath = Path.GetFullPath(Path.Combine(rootFullPath, relativePath));

            // Guard against path traversal outside uploads root (including sibling prefix directories)
            if (!targetFullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Rejected local delete outside uploads directory for PublicId {PublicId}", publicId);
                return Task.CompletedTask;
            }

            if (File.Exists(targetFullPath))
            {
                File.Delete(targetFullPath);
            }

            return Task.CompletedTask;
        }

        private async Task<MediaUploadResult> SaveStreamAsync(
            Stream fileStream,
            string extension,
            string folder,
            string mediaType,
            CancellationToken cancellationToken)
        {
            var safeFolder = SanitizeFolder(folder);
            var targetDirectory = Path.Combine(_uploadsRootPath, safeFolder);
            Directory.CreateDirectory(targetDirectory);

            var storedFileName = $"{UuidGenerator.NewUuidV7():N}{extension}";
            var filePath = Path.Combine(targetDirectory, storedFileName);

            if (fileStream.CanSeek)
            {
                fileStream.Position = 0;
            }

            await using (var destination = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await fileStream.CopyToAsync(destination, cancellationToken);
            }

            var fileInfo = new FileInfo(filePath);
            var relativeKey = $"{safeFolder}/{storedFileName}";

            return new MediaUploadResult
            {
                Url = $"/uploads/{relativeKey}",
                PublicId = $"{LocalPublicIdPrefix}{relativeKey}",
                Format = extension.TrimStart('.'),
                Bytes = fileInfo.Length,
                MediaType = mediaType
            };
        }

        private static string SanitizeFolder(string folder)
        {
            var segments = folder
                .Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var baseFolder = segments.Length > 0 ? segments[0].ToLowerInvariant() : string.Empty;
            var safeBase = baseFolder switch
            {
                "avatars" or "covers" or "posts" or "chat" => baseFolder,
                _ => "misc"
            };

            if (segments.Length > 1 && Guid.TryParseExact(segments[1], "N", out var ownerGuid))
            {
                return $"{safeBase}/{ownerGuid:N}";
            }

            return safeBase;
        }
    }
}
