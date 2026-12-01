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
    /// Exposes 2-level post comment and reply endpoints.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api")]
    public class CommentsController : ControllerBase
    {
        private readonly ICommentService _commentService;
        private readonly IValidator<CreateCommentRequest> _createCommentValidator;
        private readonly IValidator<UpdateCommentRequest> _updateCommentValidator;

        /// <summary>
        /// Initializes a new instance of the <see cref="CommentsController"/> class.
        /// </summary>
        public CommentsController(
            ICommentService commentService,
            IValidator<CreateCommentRequest> createCommentValidator,
            IValidator<UpdateCommentRequest> updateCommentValidator)
        {
            _commentService = commentService;
            _createCommentValidator = createCommentValidator;
            _updateCommentValidator = updateCommentValidator;
        }

        /// <summary>
        /// Retrieves paginated root comments or replies (when <paramref name="parentId"/> is provided) for a post.
        /// </summary>
        /// <param name="id">The post identifier.</param>
        /// <param name="parentId">Optional parent comment identifier to load replies.</param>
        /// <param name="cursor">Optional Base64Url cursor from the previous page.</param>
        /// <param name="limit">Page size (default 15, max 30).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paginated list of comments.</returns>
        [HttpGet("posts/{id:guid}/comments")]
        [ProducesResponseType(typeof(CursorPagedResponse<CommentResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<CursorPagedResponse<CommentResponse>>> GetComments(
            Guid id,
            [FromQuery] Guid? parentId = null,
            [FromQuery] string? cursor = null,
            [FromQuery] int limit = 15,
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _commentService.GetCommentsAsync(
                currentUserId,
                id,
                parentId,
                cursor,
                limit,
                cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Creates a root comment or reply on a visible post (automatically enforces 2-level max depth).
        /// </summary>
        /// <param name="id">The post identifier.</param>
        /// <param name="request">The comment creation payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The created comment.</returns>
        [HttpPost("posts/{id:guid}/comments")]
        [EnableRateLimiting(RateLimitExtensions.CreateCommentPolicy)]
        [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<CommentResponse>> CreateComment(
            Guid id,
            [FromBody] CreateCommentRequest request,
            CancellationToken cancellationToken)
        {
            var validationResult = await _createCommentValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var created = await _commentService.CreateCommentAsync(currentUserId, id, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, created);
        }

        /// <summary>
        /// Updates the content of a comment owned by the authenticated user.
        /// </summary>
        /// <param name="id">The comment identifier.</param>
        /// <param name="request">The updated comment payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated comment.</returns>
        [HttpPut("comments/{id:guid}")]
        [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<CommentResponse>> UpdateComment(
            Guid id,
            [FromBody] UpdateCommentRequest request,
            CancellationToken cancellationToken)
        {
            var validationResult = await _updateCommentValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var updated = await _commentService.UpdateCommentAsync(currentUserId, id, request, cancellationToken);
            return Ok(updated);
        }

        /// <summary>
        /// Soft-deletes a comment when requested by the comment author or the parent post's author.
        /// </summary>
        /// <param name="id">The comment identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpDelete("comments/{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> DeleteComment(
            Guid id,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            await _commentService.DeleteCommentAsync(currentUserId, id, cancellationToken);
            return NoContent();
        }
    }
}
