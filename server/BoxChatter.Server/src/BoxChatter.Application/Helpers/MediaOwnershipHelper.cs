using BoxChatter.Domain.Exceptions;

namespace BoxChatter.Application.Helpers
{
    /// <summary>
    /// Validates that uploaded media asset public identifiers belong to the authenticated user.
    /// </summary>
    public static class MediaOwnershipHelper
    {
        /// <summary>
        /// Determines whether a storage public identifier is scoped to the specified user.
        /// </summary>
        /// <param name="publicId">The storage asset public identifier.</param>
        /// <param name="userId">The user identifier.</param>
        /// <returns><c>true</c> if the asset path is safely scoped to the user; otherwise, <c>false</c>.</returns>
        public static bool IsAssetOwnedByUser(string publicId, Guid userId)
        {
            if (string.IsNullOrWhiteSpace(publicId) || publicId.Contains("..", StringComparison.Ordinal))
            {
                return false;
            }

            return publicId.Contains($"/{userId:N}/", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Validates that a newly requested public identifier is owned by <paramref name="currentUserId"/>
        /// unless it matches an already-persisted <paramref name="currentPublicId"/>.
        /// </summary>
        /// <param name="requestedPublicId">The incoming public identifier from the request.</param>
        /// <param name="currentPublicId">The existing public identifier already saved for the entity.</param>
        /// <param name="currentUserId">The authenticated user identifier.</param>
        /// <exception cref="AppException">Thrown with status 403 if the asset does not belong to the user.</exception>
        public static void ValidateMediaOwnership(
            string? requestedPublicId,
            string? currentPublicId,
            Guid currentUserId)
        {
            if (string.IsNullOrWhiteSpace(requestedPublicId)
                || string.Equals(requestedPublicId, currentPublicId, StringComparison.Ordinal))
            {
                return;
            }

            if (!IsAssetOwnedByUser(requestedPublicId, currentUserId))
            {
                throw new AppException("You do not have permission to reference this media asset.", 403);
            }
        }

        /// <summary>
        /// Strictly validates a newly attached post media asset by requiring a user-scoped
        /// <paramref name="publicId"/> and an HTTP/HTTPS <paramref name="url"/> pointing to allowed storage.
        /// </summary>
        /// <param name="publicId">The storage asset public identifier.</param>
        /// <param name="url">The media asset URL.</param>
        /// <param name="currentUserId">The authenticated user identifier.</param>
        /// <exception cref="AppException">
        /// Thrown with status 400 if <paramref name="publicId"/> or <paramref name="url"/> is invalid,
        /// or 403 if the asset does not belong to <paramref name="currentUserId"/> or an allowed storage origin.
        /// </exception>
        public static void ValidatePostMediaAsset(string? publicId, string? url, Guid currentUserId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
            {
                throw new AppException("Media PublicId is required.", 400);
            }

            if (!IsAssetOwnedByUser(publicId, currentUserId))
            {
                throw new AppException("You do not have permission to reference this media asset.", 403);
            }

            if (string.IsNullOrWhiteSpace(url)
                || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new AppException("Media URL must be a valid HTTP or HTTPS URL.", 400);
            }

            var isAllowedLocalStorage = uri.AbsolutePath.StartsWith("/uploads/posts/", StringComparison.OrdinalIgnoreCase);
            var isAllowedCloudinary = uri.Host.Equals("res.cloudinary.com", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".res.cloudinary.com", StringComparison.OrdinalIgnoreCase);

            if ((!isAllowedLocalStorage && !isAllowedCloudinary)
                || !uri.AbsolutePath.Contains($"/{currentUserId:N}/", StringComparison.OrdinalIgnoreCase))
            {
                throw new AppException("You do not have permission to reference this media URL.", 403);
            }
        }

        /// <summary>
        /// Strictly validates a chat attachment or group avatar asset uploaded by <paramref name="currentUserId"/>.
        /// </summary>
        /// <param name="publicId">The storage asset public identifier.</param>
        /// <param name="url">The media asset URL.</param>
        /// <param name="currentUserId">The authenticated user identifier.</param>
        public static void ValidateChatMediaAsset(string? publicId, string? url, Guid currentUserId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
            {
                throw new AppException("Media PublicId is required.", 400);
            }

            if (!IsAssetOwnedByUser(publicId, currentUserId))
            {
                throw new AppException("You do not have permission to reference this media asset.", 403);
            }

            if (string.IsNullOrWhiteSpace(url)
                || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new AppException("Media URL must be a valid HTTP or HTTPS URL.", 400);
            }

            var isAllowedLocalStorage = uri.AbsolutePath.StartsWith("/uploads/chat/", StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.StartsWith("/uploads/avatars/", StringComparison.OrdinalIgnoreCase);
            var isAllowedCloudinary = uri.Host.Equals("res.cloudinary.com", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".res.cloudinary.com", StringComparison.OrdinalIgnoreCase);

            if ((!isAllowedLocalStorage && !isAllowedCloudinary)
                || !uri.AbsolutePath.Contains($"/{currentUserId:N}/", StringComparison.OrdinalIgnoreCase))
            {
                throw new AppException("You do not have permission to reference this media URL.", 403);
            }
        }
    }
}
