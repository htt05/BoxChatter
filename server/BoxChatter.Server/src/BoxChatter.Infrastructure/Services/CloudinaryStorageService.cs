using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Stores uploaded images and files in Cloudinary via its signed REST API without external SDK dependencies.
    /// </summary>
    public sealed class CloudinaryStorageService : IFileStorageService, IDisposable
    {
        private readonly HttpClient _httpClient;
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
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri($"https://api.cloudinary.com/v1_1/{_settings.CloudName}/")
            };
        }

        /// <inheritdoc />
        public Task<MediaUploadResult> UploadImageAsync(
            Stream fileStream,
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            return UploadCoreAsync(
                fileStream,
                fileName,
                contentType: "application/octet-stream",
                folder,
                resourceType: "image",
                mediaType: "image",
                cancellationToken);
        }

        /// <inheritdoc />
        public Task<MediaUploadResult> UploadFileAsync(
            Stream fileStream,
            string fileName,
            string contentType,
            string folder,
            CancellationToken cancellationToken = default)
        {
            return UploadCoreAsync(
                fileStream,
                fileName,
                contentType,
                folder,
                resourceType: "raw",
                mediaType: "file",
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string publicId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(publicId) || publicId.StartsWith("local:", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            var parameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["public_id"] = publicId,
                ["timestamp"] = timestamp
            };

            var signature = ComputeSignature(parameters, _settings.ApiSecret);

            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["public_id"] = publicId,
                ["timestamp"] = timestamp,
                ["api_key"] = _settings.ApiKey,
                ["signature"] = signature
            });

            using var response = await _httpClient.PostAsync("image/destroy", content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning(
                    "Cloudinary deletion failed for PublicId {PublicId} ({StatusCode}): {Body}",
                    publicId,
                    (int)response.StatusCode,
                    body);
                return;
            }

            var imageBody = await response.Content.ReadAsStringAsync(cancellationToken);
            if (imageBody.Contains("\"not found\"", StringComparison.OrdinalIgnoreCase))
            {
                using var rawContent = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["public_id"] = publicId,
                    ["timestamp"] = timestamp,
                    ["api_key"] = _settings.ApiKey,
                    ["signature"] = signature
                });

                using var rawResponse = await _httpClient.PostAsync("raw/destroy", rawContent, cancellationToken);
                if (!rawResponse.IsSuccessStatusCode)
                {
                    var rawBody = await rawResponse.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogWarning(
                        "Cloudinary raw deletion failed for PublicId {PublicId} ({StatusCode}): {Body}",
                        publicId,
                        (int)rawResponse.StatusCode,
                        rawBody);
                }
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _httpClient.Dispose();
        }

        private async Task<MediaUploadResult> UploadCoreAsync(
            Stream fileStream,
            string fileName,
            string contentType,
            string folder,
            string resourceType,
            string mediaType,
            CancellationToken cancellationToken)
        {
            if (fileStream.CanSeek)
            {
                fileStream.Position = 0;
            }

            var targetFolder = BuildFolderPath(folder);
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            const string ImageIncomingTransformation = "c_limit,w_1600,h_1600,q_auto:good,f_auto";
            var parameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["folder"] = targetFolder,
                ["timestamp"] = timestamp,
                ["unique_filename"] = "true",
                ["use_filename"] = "false"
            };

            if (string.Equals(resourceType, "image", StringComparison.Ordinal))
            {
                parameters["transformation"] = ImageIncomingTransformation;
            }

            var signature = ComputeSignature(parameters, _settings.ApiSecret);

            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(_settings.ApiKey), "api_key");
            form.Add(new StringContent(timestamp), "timestamp");
            form.Add(new StringContent(targetFolder), "folder");
            form.Add(new StringContent("true"), "unique_filename");
            form.Add(new StringContent("false"), "use_filename");
            if (string.Equals(resourceType, "image", StringComparison.Ordinal))
            {
                form.Add(new StringContent(ImageIncomingTransformation), "transformation");
            }
            form.Add(new StringContent(signature), "signature");

            using var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
            form.Add(streamContent, "file", fileName);

            using var response = await _httpClient.PostAsync($"{resourceType}/upload", form, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Cloudinary {ResourceType} upload failed ({StatusCode}): {Body}", resourceType, (int)response.StatusCode, responseBody);
                throw new AppException("Media upload to cloud storage failed.", 502);
            }

            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;

            return new MediaUploadResult
            {
                Url = GetOptionalString(root, "secure_url") ?? GetOptionalString(root, "url") ?? string.Empty,
                PublicId = GetOptionalString(root, "public_id") ?? string.Empty,
                Width = mediaType == "image" ? GetOptionalInt(root, "width") : null,
                Height = mediaType == "image" ? GetOptionalInt(root, "height") : null,
                Format = GetOptionalString(root, "format") ?? Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant(),
                Bytes = GetOptionalLong(root, "bytes"),
                MediaType = mediaType
            };
        }

        private string BuildFolderPath(string folder)
        {
            var prefix = string.IsNullOrWhiteSpace(_settings.FolderPrefix)
                ? "boxchatter"
                : _settings.FolderPrefix.Trim('/');
            var safeFolder = folder.Trim('/');
            return $"{prefix}/{safeFolder}";
        }

        private static string ComputeSignature(SortedDictionary<string, string> parameters, string apiSecret)
        {
            var payload = string.Join("&", parameters.Select(kvp => $"{kvp.Key}={kvp.Value}")) + apiSecret;
            var hash = SHA1.HashData(Encoding.UTF8.GetBytes(payload));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        private static string? GetOptionalString(JsonElement root, string propertyName)
        {
            return root.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
                ? prop.GetString()
                : null;
        }

        private static int? GetOptionalInt(JsonElement root, string propertyName)
        {
            return root.TryGetProperty(propertyName, out var prop) && prop.TryGetInt32(out var value) && value > 0
                ? value
                : null;
        }

        private static long GetOptionalLong(JsonElement root, string propertyName)
        {
            return root.TryGetProperty(propertyName, out var prop) && prop.TryGetInt64(out var value)
                ? value
                : 0;
        }
    }
}
