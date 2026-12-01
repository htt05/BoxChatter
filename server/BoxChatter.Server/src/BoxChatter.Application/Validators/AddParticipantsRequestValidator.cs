using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="AddParticipantsRequest"/> payloads.
    /// </summary>
    public class AddParticipantsRequestValidator : AbstractValidator<AddParticipantsRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AddParticipantsRequestValidator"/> class.
        /// </summary>
        public AddParticipantsRequestValidator()
        {
            RuleFor(x => x.UserIds)
                .NotNull()
                .WithMessage("UserIds cannot be null.")
                .Must(ids => ids is not null && ids.Any(id => id != Guid.Empty))
                .WithMessage("At least one valid user ID is required.");
        }
    }
}
