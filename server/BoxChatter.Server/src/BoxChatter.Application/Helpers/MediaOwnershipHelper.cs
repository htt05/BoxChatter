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
    }
}
