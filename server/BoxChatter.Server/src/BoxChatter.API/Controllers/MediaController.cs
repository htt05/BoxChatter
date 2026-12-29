using BoxChatter.API.Extensions;
using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BoxChatter.API.Controllers
{
    /// <summary>
    /// Handles authenticated media and attachment uploads.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/media")]
    public class MediaController : ControllerBase
    {
        private readonly IFileStorageService _fileStorageService;

        /// <summary>
        /// Initializes a new instance of the <see cref="MediaController"/> class.
        /// </summary>
        /// <param name="fileStorageService">The configured media storage service.</param>
        public MediaController(IFileStorageService fileStorageService)
        {
            _fileStorageService = fileStorageService;
        }

        /// <summary>
        /// Uploads an image or chat file attachment after validating size, extension, and magic bytes.
        /// </summary>
        /// <param name="file">The uploaded file payload.</param>
        /// <param name="category">The upload category (<c>avatar</c>, <c>cover</c>, <c>post</c>, or <c>chat</c>).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The stored file URL, public ID, dimensions, and media type.</returns>
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MediaUploadValidator.MaxImageBytes + 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = MediaUploadValidator.MaxImageBytes + 1024 * 1024)]
        [ProducesResponseType(typeof(MediaUploadResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<MediaUploadResponse>> Upload(
            IFormFile? file,
            [FromForm] string category,
            CancellationToken cancellationToken)
        {
            if (Request?.Form?.Files.Count > 1)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Bad Request",
                    detail: "Only one file per upload request is allowed.");
            }

            if (file is null)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Bad Request",
                    detail: "File is required.");
            }

            await using var stream = file.OpenReadStream();
            var validated = MediaUploadValidator.ValidateAndResolve(
                stream,
                file.FileName,
                file.Length,
                category);

            var currentUserId = User.GetCurrentUserId();
            var scopedFolder = $"{validated.Folder}/{currentUserId:N}";

            var uploadResult = validated.IsImage
                ? await _fileStorageService.UploadImageAsync(
                    stream,
                    file.FileName,
                    scopedFolder,
                    cancellationToken)
                : await _fileStorageService.UploadFileAsync(
                    stream,
                    file.FileName,
                    file.ContentType ?? "application/octet-stream",
                    scopedFolder,
                    cancellationToken);

            var resolvedUrl = ResolvePublicUrl(uploadResult.Url);

            return Ok(new MediaUploadResponse
            {
                Url = resolvedUrl,
                PublicId = uploadResult.PublicId,
                Width = uploadResult.Width,
                Height = uploadResult.Height,
                MediaType = uploadResult.MediaType
            });
        }

        /// <summary>
        /// Deletes an uploaded media asset owned by the current user (best-effort cleanup for canceled drafts).
        /// </summary>
        /// <param name="publicId">The storage provider asset identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns><c>204 No Content</c> when deleted or already absent; <c>403 Forbidden</c> if not owned by caller.</returns>
        [HttpDelete]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Delete(
            [FromQuery] string publicId,
            CancellationToken cancellationToken)
        {
            var normalizedId = publicId?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedId))
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Bad Request",
                    detail: "publicId is required.");
            }

            var currentUserId = User.GetCurrentUserId();
            if (!MediaOwnershipHelper.IsAssetOwnedByUser(normalizedId, currentUserId))
            {
                return Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Forbidden",
                    detail: "You do not have permission to delete this media asset.");
            }

            await _fileStorageService.DeleteAsync(normalizedId, cancellationToken);
            return NoContent();
        }

        private string ResolvePublicUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url) || !url.StartsWith('/'))
            {
                return url;
            }

            return $"{Request.Scheme}://{Request.Host}{url}";
        }
    }
}
