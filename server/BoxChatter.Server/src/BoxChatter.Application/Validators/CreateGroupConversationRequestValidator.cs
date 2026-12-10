using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="CreateGroupConversationRequest"/> payloads.
    /// </summary>
    public class CreateGroupConversationRequestValidator : AbstractValidator<CreateGroupConversationRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CreateGroupConversationRequestValidator"/> class.
        /// </summary>
        public CreateGroupConversationRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .WithMessage("Group name is required.")
                .Must(name => name is not null && name.Trim().Length is >= 2 and <= 100)
                .WithMessage("Group name must be between 2 and 100 characters.");

            RuleFor(x => x.ParticipantIds)
                .NotNull()
                .WithMessage("ParticipantIds cannot be null.")
                .Must(ids => ids is not null && ids.Where(id => id != Guid.Empty).Distinct().Count() >= 2)
                .WithMessage("A group chat requires at least 2 other participants.");
        }
    }
}
