using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="RemovePushSubscriptionRequest"/> payloads.
    /// </summary>
    public class RemovePushSubscriptionRequestValidator : AbstractValidator<RemovePushSubscriptionRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RemovePushSubscriptionRequestValidator"/> class.
        /// </summary>
        public RemovePushSubscriptionRequestValidator()
        {
            RuleFor(x => x.Endpoint)
                .NotEmpty().WithMessage("Push endpoint is required.")
                .MaximumLength(1024).WithMessage("Push endpoint must not exceed 1024 characters.");
        }
    }
}
