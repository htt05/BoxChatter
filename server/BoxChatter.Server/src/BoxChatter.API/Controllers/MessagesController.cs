using BoxChatter.API.Extensions;
using BoxChatter.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BoxChatter.API.Controllers
{
    /// <summary>
    /// Exposes message-specific endpoints such as message recall.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/messages")]
    public class MessagesController : ControllerBase
    {
        private readonly IMessageService _messageService;

        /// <summary>
        /// Initializes a new instance of the <see cref="MessagesController"/> class.
        /// </summary>
        /// <param name="messageService">The chat message service.</param>
        public MessagesController(IMessageService messageService)
        {
            _messageService = messageService;
        }

        /// <summary>
        /// Recalls a message owned by the authenticated user and removes any attached media asset.
        /// </summary>
        /// <param name="id">The message identifier.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>No content on success.</returns>
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> DeleteMessage(
            Guid id,
            CancellationToken cancellationToken)
        {
            var currentUserId = User.GetCurrentUserId();
            await _messageService.DeleteMessageAsync(currentUserId, id, cancellationToken);
            return NoContent();
        }
    }
}
