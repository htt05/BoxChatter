using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="MarkAsReadRequest"/> payloads.
    /// </summary>
    public class MarkAsReadRequestValidator : AbstractValidator<MarkAsReadRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MarkAsReadRequestValidator"/> class.
        /// </summary>
        public MarkAsReadRequestValidator()
        {
            RuleFor(x => x.MessageId)
                .NotEmpty()
                .WithMessage("MessageId is required.");
        }
    }
}
