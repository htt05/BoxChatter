using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="UpdateConversationThemeRequest"/> payloads.
    /// </summary>
    public class UpdateConversationThemeRequestValidator : AbstractValidator<UpdateConversationThemeRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateConversationThemeRequestValidator"/> class.
        /// </summary>
        public UpdateConversationThemeRequestValidator()
        {
            RuleFor(x => x.ThemeColor)
                .NotEmpty()
                .WithMessage("Theme color is required.")
                .Matches("^#[0-9A-Fa-f]{6}$")
                .WithMessage("Theme color must be a valid 6-digit hex color code (e.g., #3b82f6).");
        }
    }
}
