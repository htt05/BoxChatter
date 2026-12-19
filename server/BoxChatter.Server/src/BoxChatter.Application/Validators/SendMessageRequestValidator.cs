using BoxChatter.Application.Models.Requests;
using BoxChatter.Domain.Enums;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="SendMessageRequest"/> payloads.
    /// </summary>
    public class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SendMessageRequestValidator"/> class.
        /// </summary>
        public SendMessageRequestValidator()
        {
            RuleFor(x => x.MessageType)
                .IsInEnum()
                .WithMessage("Invalid message type.")
                .Must(type => type != MessageType.System && type != MessageType.Call)
                .WithMessage("System and call messages cannot be created by clients.");

            RuleFor(x => x.Content)
                .MaximumLength(5000)
                .WithMessage("Message content must not exceed 5000 characters.");

            RuleFor(x => x)
                .Must(x => !string.IsNullOrWhiteSpace(x.Content) || !string.IsNullOrWhiteSpace(x.MediaUrl))
                .WithMessage("Message must contain text content or a media attachment.");

            RuleFor(x => x)
                .Must(x => x.MessageType == MessageType.Text || !string.IsNullOrWhiteSpace(x.MediaUrl))
                .WithMessage("MediaUrl is required for image and file messages.");

            When(x => x.ReplyToMessageId.HasValue, () =>
            {
                RuleFor(x => x.ReplyToMessageId!.Value)
                    .NotEqual(Guid.Empty)
                    .WithMessage("ReplyToMessageId must be a valid non-empty identifier.");
            });
        }
    }
}
