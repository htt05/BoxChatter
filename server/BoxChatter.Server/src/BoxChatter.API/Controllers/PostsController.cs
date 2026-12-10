using BoxChatter.API.Extensions;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BoxChatter.API.Controllers
{
    /// <summary>
    /// Exposes News Feed, user profile wall, post CRUD, and like toggle endpoints.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/posts")]
    public class PostsController : ControllerBase
    {
        private readonly IPostService _postService;
        private readonly IValidator<CreatePostRequest> _createPostValidator;
        private readonly IValidator<UpdatePostRequest> _updatePostValidator;

        /// <summary>
        /// Initializes a new instance of the <see cref="PostsController"/> class.
        /// </summary>
        public PostsController(
            IPostService postService,
            IValidator<CreatePostRequest> createPostValidator,
            IValidator<UpdatePostRequest> updatePostValidator)
        {
            _postService = postService;
            _createPostValidator = createPostValidator;
            _updatePostValidator = updatePostValidator;
        }

        /// <summary>
        /// Retrieves the authenticated user's News Feed using composite cursor pagination.
        /// </summary>
        /// <param name="cursor">Optional Base64Url cursor from the previous page.</param>
        /// <param name="limit">Page size (default 10, max 30).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paginated page of visible posts.</returns>
        [HttpGet("feed")]
        [ProducesResponseType(typeof(CursorPagedResponse<PostResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<CursorPagedResponse<PostResponse>>> GetFeed(
            [FromQuery] string? cursor = null,
            [FromQuery] int limit = 10,
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _postService.GetFeedAsync(currentUserId, cursor, limit, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Retrieves visible posts on the specified user's profile wall.
        /// </summary>
        /// <param name="id">The target user identifier.</param>
        /// <param name="cursor">Optional Base64Url cursor from the previous page.</param>
        /// <param name="limit">Page size (default 10, max 30).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paginated page of visible posts on the user's wall.</returns>
        [HttpGet("/api/users/{id:guid}/posts")]
        [ProducesResponseType(typeof(CursorPagedResponse<PostResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<CursorPagedResponse<PostResponse>>> GetUserPosts(
            Guid id,
            [FromQuery] string? cursor = null,
            [FromQuery] int limit = 10,
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _postService.GetUserPostsAsync(currentUserId, id, cursor, limit, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Retrieves a single post by identifier after enforcing block and privacy checks.
        /// </summary>
        /// <param name="id">The post identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The post details.</returns>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(PostResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PostResponse>> GetPostById(
            Guid id,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _postService.GetPostByIdAsync(currentUserId, id, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Creates a new post with optional text content and up to 10 media attachments.
        /// </summary>
        /// <param name="request">The post creation payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The created post.</returns>
        [HttpPost]
        [EnableRateLimiting(RateLimitExtensions.CreatePostPolicy)]
        [ProducesResponseType(typeof(PostResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<PostResponse>> CreatePost(
            [FromBody] CreatePostRequest request,
            CancellationToken cancellationToken)
        {
            var validationResult = await _createPostValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var created = await _postService.CreatePostAsync(currentUserId, request, cancellationToken);
            return CreatedAtAction(nameof(GetPostById), new { id = created.Id }, created);
        }

        /// <summary>
        /// Updates an existing post owned by the authenticated user.
        /// </summary>
        /// <param name="id">The post identifier.</param>
        /// <param name="request">The updated post payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated post.</returns>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(PostResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PostResponse>> UpdatePost(
            Guid id,
            [FromBody] UpdatePostRequest request,
            CancellationToken cancellationToken)
        {
            var validationResult = await _updatePostValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var updated = await _postService.UpdatePostAsync(currentUserId, id, request, cancellationToken);
            return Ok(updated);
        }

        /// <summary>
        /// Soft-deletes a post owned by the authenticated user and removes its media assets from storage.
        /// </summary>
        /// <param name="id">The post identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> DeletePost(
            Guid id,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            await _postService.DeletePostAsync(currentUserId, id, cancellationToken);
            return NoContent();
        }

        /// <summary>
        /// Toggles Like/Unlike on a visible post idempotently.
        /// </summary>
        /// <param name="id">The post identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated like state and total likes count.</returns>
        [HttpPost("{id:guid}/like")]
        [ProducesResponseType(typeof(PostLikeResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PostLikeResponse>> ToggleLike(
            Guid id,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _postService.ToggleLikeAsync(currentUserId, id, cancellationToken);
            return Ok(result);
        }
    }
}
