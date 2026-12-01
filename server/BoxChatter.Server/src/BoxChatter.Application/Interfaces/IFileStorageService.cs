using BoxChatter.Application.Models.Responses;

namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Abstracts media and file storage operations across cloud and local providers.
    /// </summary>
    public interface IFileStorageService
    {
        /// <summary>
        /// Uploads an image stream to the target sub-folder.
        /// </summary>
        /// <param name="fileStream">The readable image stream.</param>
        /// <param name="fileName">The original file name including extension.</param>
        /// <param name="folder">The logical sub-folder (e.g., <c>avatars</c>, <c>covers</c>, <c>posts</c>).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The upload metadata including URL and public identifier.</returns>
        Task<MediaUploadResult> UploadImageAsync(
            Stream fileStream,
            string fileName,
            string folder,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Uploads a general attachment stream to the target sub-folder.
        /// </summary>
        /// <param name="fileStream">The readable file stream.</param>
        /// <param name="fileName">The original file name including extension.</param>
        /// <param name="contentType">The MIME content type of the file.</param>
        /// <param name="folder">The logical sub-folder (e.g., <c>chat</c>).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The upload metadata including URL and public identifier.</returns>
        Task<MediaUploadResult> UploadFileAsync(
            Stream fileStream,
            string fileName,
            string contentType,
            string folder,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a previously stored asset by its public identifier.
        /// </summary>
        /// <param name="publicId">The storage provider asset identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous deletion.</returns>
        Task DeleteAsync(string publicId, CancellationToken cancellationToken = default);
    }
}
