using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Exceptions;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Stores uploaded images and files in Cloudinary.
    /// </summary>
    public class CloudinaryStorageService : IFileStorageService
    {
        private readonly Cloudinary _cloudinary;
        private readonly CloudinarySettings _settings;
        private readonly ILogger<CloudinaryStorageService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="CloudinaryStorageService"/> class.
        /// </summary>
        /// <param name="settings">The Cloudinary configuration settings.</param>
        /// <param name="logger">The logger instance.</param>
        public CloudinaryStorageService(
            IOptions<CloudinarySettings> settings,
            ILogger<CloudinaryStorageService> logger)
        {
            _settings = settings.Value;
            _logger = logger;

            var account = new Account(_settings.CloudName, _settings.ApiKey, _settings.ApiSecret);
            _cloudinary = new Cloudinary(account)
            {
                Api = { Secure = true }
            };
        }

        /// <inheritdoc />
        public async Task<MediaUploadResult> UploadImageAsync(
            Stream fileStream,
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var targetFolder = BuildFolderPath(folder);
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(fileName, fileStream),
                Folder = targetFolder,
                UseFilename = false,
                UniqueFilename = true,
                Overwrite = false
            };

            var result = await _cloudinary.UploadAsync(uploadParams, cancellationToken);
            if (result.Error is not null)
            {
                _logger.LogError("Cloudinary image upload failed: {Message}", result.Error.Message);
                throw new AppException($"Media upload failed: {result.Error.Message}", 502);
            }

            return new MediaUploadResult
            {
                Url = result.SecureUrl?.ToString() ?? result.Url?.ToString() ?? string.Empty,
                PublicId = result.PublicId ?? string.Empty,
                Width = result.Width > 0 ? result.Width : null,
                Height = result.Height > 0 ? result.Height : null,
                Format = result.Format ?? Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant(),
                Bytes = result.Bytes,
                MediaType = "image"
            };
        }

        /// <inheritdoc />
        public async Task<MediaUploadResult> UploadFileAsync(
            Stream fileStream,
            string fileName,
            string contentType,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var targetFolder = BuildFolderPath(folder);
            var uploadParams = new RawUploadParams
            {
                File = new FileDescription(fileName, fileStream),
                Folder = targetFolder,
                UseFilename = false,
                UniqueFilename = true,
                Overwrite = false
            };

            var result = await _cloudinary.UploadAsync(uploadParams, "raw", cancellationToken);
            if (result.Error is not null)
            {
                _logger.LogError("Cloudinary file upload failed: {Message}", result.Error.Message);
                throw new AppException($"File upload failed: {result.Error.Message}", 502);
            }

            return new MediaUploadResult
            {
                Url = result.SecureUrl?.ToString() ?? result.Url?.ToString() ?? string.Empty,
                PublicId = result.PublicId ?? string.Empty,
                Width = null,
                Height = null,
                Format = result.Format ?? Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant(),
                Bytes = result.Bytes,
                MediaType = "file"
            };
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string publicId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(publicId) || publicId.StartsWith("local:", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var deleteParams = new DeletionParams(publicId);
            var result = await _cloudinary.DestroyAsync(deleteParams);

            if (result.Error is not null)
            {
                _logger.LogWarning(
                    "Cloudinary deletion failed for PublicId {PublicId}: {Message}",
                    publicId,
                    result.Error.Message);
            }
        }

        private string BuildFolderPath(string folder)
        {
            var prefix = string.IsNullOrWhiteSpace(_settings.FolderPrefix)
                ? "boxchatter"
                : _settings.FolderPrefix.Trim('/');
            var safeFolder = folder.Trim('/');
            return $"{prefix}/{safeFolder}";
        }
    }
}
