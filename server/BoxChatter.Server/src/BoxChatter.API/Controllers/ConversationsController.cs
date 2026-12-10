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
    /// Exposes endpoints for managing direct and group chat conversations, messages, and read receipts.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/conversations")]
    public class ConversationsController : ControllerBase
    {
        private readonly IConversationService _conversationService;
        private readonly IMessageService _messageService;
        private readonly IValidator<CreateGroupConversationRequest> _createGroupValidator;
        private readonly IValidator<UpdateGroupConversationRequest> _updateGroupValidator;
        private readonly IValidator<UpdateConversationThemeRequest> _updateThemeValidator;
        private readonly IValidator<AddParticipantsRequest> _addParticipantsValidator;
        private readonly IValidator<SendMessageRequest> _sendMessageValidator;
        private readonly IValidator<MarkAsReadRequest> _markAsReadValidator;

        /// <summary>
        /// Initializes a new instance of the <see cref="ConversationsController"/> class.
        /// </summary>
        public ConversationsController(
            IConversationService conversationService,
            IMessageService messageService,
            IValidator<CreateGroupConversationRequest> createGroupValidator,
            IValidator<UpdateGroupConversationRequest> updateGroupValidator,
            IValidator<UpdateConversationThemeRequest> updateThemeValidator,
            IValidator<AddParticipantsRequest> addParticipantsValidator,
            IValidator<SendMessageRequest> sendMessageValidator,
            IValidator<MarkAsReadRequest> markAsReadValidator)
        {
            _conversationService = conversationService;
            _messageService = messageService;
            _createGroupValidator = createGroupValidator;
            _updateGroupValidator = updateGroupValidator;
            _updateThemeValidator = updateThemeValidator;
            _addParticipantsValidator = addParticipantsValidator;
            _sendMessageValidator = sendMessageValidator;
            _markAsReadValidator = markAsReadValidator;
        }

        /// <summary>
        /// Retrieves all conversations the authenticated user participates in ordered by latest activity.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The list of conversations.</returns>
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<ConversationResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<ConversationResponse>>> GetConversations(
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _conversationService.GetConversationsAsync(currentUserId, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Retrieves details of a specific conversation for an authorized participant.
        /// </summary>
        /// <param name="id">The conversation identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The conversation details.</returns>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ConversationResponse>> GetConversationById(
            Guid id,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _conversationService.GetConversationByIdAsync(currentUserId, id, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Gets an existing direct conversation with <paramref name="targetUserId"/> or creates a new one.
        /// </summary>
        /// <param name="targetUserId">The counterpart user identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The direct conversation.</returns>
        [HttpPost("direct/{targetUserId:guid}")]
        [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ConversationResponse>> GetOrCreateDirectConversation(
            Guid targetUserId,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var (conversation, isCreated) = await _conversationService.GetOrCreateDirectConversationAsync(
                currentUserId,
                targetUserId,
                cancellationToken);

            return isCreated
                ? StatusCode(StatusCodes.Status201Created, conversation)
                : Ok(conversation);
        }

        /// <summary>
        /// Retrieves the public profile of the BoxChatter AI assistant.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The AI bot profile if enabled and seeded; otherwise 404.</returns>
        [HttpGet("ai-bot")]
        [ProducesResponseType(typeof(UserSummaryResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserSummaryResponse>> GetAiBotProfile(CancellationToken cancellationToken)
        {
            var bot = await _conversationService.GetAiBotProfileAsync(cancellationToken);
            if (bot is null)
            {
                return NotFound();
            }

            return Ok(bot);
        }

        /// <summary>
        /// Gets an existing direct conversation with the BoxChatter AI bot or creates a new one.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The direct conversation with BoxChatter AI.</returns>
        [HttpPost("ai-bot")]
        [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<ConversationResponse>> GetOrCreateAiBotConversation(
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            var (conversation, isCreated) = await _conversationService.GetOrCreateAiBotConversationAsync(
                currentUserId,
                cancellationToken);

            return isCreated
                ? StatusCode(StatusCodes.Status201Created, conversation)
                : Ok(conversation);
        }

        /// <summary>
        /// Creates a new group conversation with at least 3 total participants.
        /// </summary>
        /// <param name="request">The group creation payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The created group conversation.</returns>
        [HttpPost("group")]
        [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ConversationResponse>> CreateGroupConversation(
            [FromBody] CreateGroupConversationRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _createGroupValidator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var created = await _conversationService.CreateGroupConversationAsync(
                currentUserId,
                request,
                cancellationToken);

            return CreatedAtAction(nameof(GetConversationById), new { id = created.Id }, created);
        }

        /// <summary>
        /// Updates the name or avatar of an existing group conversation (Admin only).
        /// </summary>
        /// <param name="id">The group conversation identifier.</param>
        /// <param name="request">The update payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated group conversation.</returns>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ConversationResponse>> UpdateGroupConversation(
            Guid id,
            [FromBody] UpdateGroupConversationRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _updateGroupValidator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var updated = await _conversationService.UpdateGroupConversationAsync(
                currentUserId,
                id,
                request,
                cancellationToken);

            return Ok(updated);
        }

        /// <summary>
        /// Updates the shared theme color of a conversation for all participants.
        /// </summary>
        /// <param name="id">The conversation identifier.</param>
        /// <param name="request">The theme color payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated conversation.</returns>
        [HttpPut("{id:guid}/theme")]
        [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ConversationResponse>> UpdateConversationTheme(
            Guid id,
            [FromBody] UpdateConversationThemeRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _updateThemeValidator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var updated = await _conversationService.UpdateConversationThemeAsync(
                currentUserId,
                id,
                request,
                cancellationToken);

            return Ok(updated);
        }

        /// <summary>
        /// Adds new participants to a group conversation (Admin only).
        /// </summary>
        /// <param name="id">The group conversation identifier.</param>
        /// <param name="request">The user identifiers to add.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The updated group conversation.</returns>
        [HttpPost("{id:guid}/participants")]
        [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ConversationResponse>> AddParticipants(
            Guid id,
            [FromBody] AddParticipantsRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _addParticipantsValidator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var updated = await _conversationService.AddParticipantsAsync(
                currentUserId,
                id,
                request,
                cancellationToken);

            return Ok(updated);
        }

        /// <summary>
        /// Removes a participant from a group conversation (Admin kick or self-leave).
        /// </summary>
        /// <param name="id">The group conversation identifier.</param>
        /// <param name="userId">The participant user identifier to remove.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpDelete("{id:guid}/participants/{userId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RemoveParticipant(
            Guid id,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            await _conversationService.RemoveParticipantAsync(currentUserId, id, userId, cancellationToken);
            return NoContent();
        }

        /// <summary>
        /// Retrieves cursor-paginated message history for a conversation ordered newest-first.
        /// </summary>
        /// <param name="id">The conversation identifier.</param>
        /// <param name="cursor">Optional Base64Url cursor from the previous page.</param>
        /// <param name="limit">Page size (default 25, max 50).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A cursor-paginated page of messages.</returns>
        [HttpGet("{id:guid}/messages")]
        [ProducesResponseType(typeof(CursorPagedResponse<MessageResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CursorPagedResponse<MessageResponse>>> GetMessages(
            Guid id,
            [FromQuery] string? cursor = null,
            [FromQuery] int limit = 25,
            CancellationToken cancellationToken = default)
        {
            var currentUserId = User.GetCurrentUserId();
            var result = await _messageService.GetMessagesAsync(currentUserId, id, cursor, limit, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Sends a new text, image, or file message inside a conversation and broadcasts it via SignalR.
        /// </summary>
        /// <param name="id">The conversation identifier.</param>
        /// <param name="request">The message payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The created message.</returns>
        [HttpPost("{id:guid}/messages")]
        [EnableRateLimiting(RateLimitExtensions.SendMessagePolicy)]
        [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<MessageResponse>> SendMessage(
            Guid id,
            [FromBody] SendMessageRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _sendMessageValidator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            var created = await _messageService.SendMessageAsync(currentUserId, id, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, created);
        }

        /// <summary>
        /// Marks messages in a conversation as read up to the specified message.
        /// </summary>
        /// <param name="id">The conversation identifier.</param>
        /// <param name="request">The read receipt payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpPut("{id:guid}/read")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> MarkAsRead(
            Guid id,
            [FromBody] MarkAsReadRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _markAsReadValidator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
            }

            var currentUserId = User.GetCurrentUserId();
            await _conversationService.MarkAsReadAsync(currentUserId, id, request.MessageId, cancellationToken);
            return NoContent();
        }
    }
}
