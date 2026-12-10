using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="UpdateCommentRequest"/> payloads.
    /// </summary>
    public class UpdateCommentRequestValidator : AbstractValidator<UpdateCommentRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateCommentRequestValidator"/> class.
        /// </summary>
        public UpdateCommentRequestValidator()
        {
            RuleFor(x => x.Content)
                .Must(c => !string.IsNullOrWhiteSpace(c))
                .WithMessage("Comment content is required.")
                .Must(c => c == null || c.Trim().Length <= 1000)
                .WithMessage("Comment content must not exceed 1000 characters.");
        }
    }
}
