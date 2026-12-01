using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="CreateCommentRequest"/> payloads.
    /// </summary>
    public class CreateCommentRequestValidator : AbstractValidator<CreateCommentRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CreateCommentRequestValidator"/> class.
        /// </summary>
        public CreateCommentRequestValidator()
        {
            RuleFor(x => x.Content)
                .Must(c => !string.IsNullOrWhiteSpace(c))
                .WithMessage("Comment content is required.")
                .Must(c => c == null || c.Trim().Length <= 1000)
                .WithMessage("Comment content must not exceed 1000 characters.");
        }
    }
}
