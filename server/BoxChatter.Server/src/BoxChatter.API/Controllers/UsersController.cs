using BoxChatter.API.Extensions;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BoxChatter.API.Controllers
{
    /// <summary>
    /// Exposes user profile, profile editing, friend-list, and user search endpoints.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/users")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IValidator<UpdateProfileRequest> _updateProfileValidator;

        /// <summary>
        /// Initializes a new instance of the <see cref="UsersController"/> class.
        /// </summary>
        /// <param name="userService">The user profile and search service.</param>
        /// <param name="updateProfileValidator">The validator for profile updates.</param>
        public UsersController(
            IUserService userService,
            IValidator<UpdateProfileRequest> updateProfileValidator)
        {
            _userService = userService;
            _updateProfileValidator = updateProfileValidator;
        }

        /// <summary>
        /// Searches active users by username or full name while excluding blocked relationships.
        /// </summary>
        /// <param name="q">The search keyword (minimum 2 characters).</param>
        /// <param name="limit">The maximum number of results to return (default 20).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A list of matching users with relationship status and mutual friends count.</returns>
        [HttpGet("search")]
        [ProducesResponseType(typeof(IReadOnlyList<UserSearchItemResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<UserSearchItemResponse>>> SearchUsers(
            [FromQuery] string? q,
            [FromQuery] int limit = 20,
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var results = await _userService.SearchUsersAsync(currentUserId, q, limit, cancellationToken);
            return Ok(results);
        }

        /// <summary>
        /// Retrieves a user's profile details tailored to the viewer's relationship status.
        /// </summary>
        /// <param name="id">The target user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The user profile details or 404 when not found or blocked by the target user.</returns>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<UserProfileResponse>> GetProfile(
            Guid id,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var profile = await _userService.GetProfileAsync(currentUserId, id, cancellationToken);
            return Ok(profile);
        }

        /// <summary>
        /// Retrieves the accepted friends list of the specified user.
        /// </summary>
        /// <param name="id">The target user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The target user's friends list.</returns>
        [HttpGet("{id:guid}/friends")]
        [ProducesResponseType(typeof(IReadOnlyList<FriendItemResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<FriendItemResponse>>> GetUserFriends(
            Guid id,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var friends = await _userService.GetUserFriendsAsync(currentUserId, id, cancellationToken);
            return Ok(friends);
        }

        /// <summary>
        /// Updates the authenticated user's profile information, avatar, and cover image.
        /// </summary>
        /// <param name="request">The updated profile details.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated user profile.</returns>
        [HttpPut("profile")]
        [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<UserProfileResponse>> UpdateProfile(
            [FromBody] UpdateProfileRequest request,
            CancellationToken cancellationToken)
        {
            var validationResult = await _updateProfileValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var updatedProfile = await _userService.UpdateProfileAsync(currentUserId, request, cancellationToken);
            return Ok(updatedProfile);
        }
    }
}
