using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="UpdateGroupConversationRequest"/> payloads.
    /// </summary>
    public class UpdateGroupConversationRequestValidator : AbstractValidator<UpdateGroupConversationRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateGroupConversationRequestValidator"/> class.
        /// </summary>
        public UpdateGroupConversationRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .WithMessage("Group name is required.")
                .Must(name => name is not null && name.Trim().Length is >= 2 and <= 100)
                .WithMessage("Group name must be between 2 and 100 characters.");
        }
    }
}
