using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates profile update requests.
    /// </summary>
    public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateProfileRequestValidator"/> class.
        /// </summary>
        public UpdateProfileRequestValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Full name is required.")
                .Must(name => name is not null && name.Trim().Length >= 2 && name.Trim().Length <= 100)
                .WithMessage("Full name must be between 2 and 100 characters.");

            RuleFor(x => x.Bio)
                .MaximumLength(500).WithMessage("Bio cannot exceed 500 characters.")
                .When(x => x.Bio is not null);

            RuleFor(x => x.AvatarUrl)
                .MaximumLength(500).WithMessage("Avatar URL cannot exceed 500 characters.")
                .Must(BeValidHttpUrl).WithMessage("Avatar URL must be a valid HTTP or HTTPS URL.")
                .When(x => !string.IsNullOrWhiteSpace(x.AvatarUrl));

            RuleFor(x => x.CoverUrl)
                .MaximumLength(500).WithMessage("Cover URL cannot exceed 500 characters.")
                .Must(BeValidHttpUrl).WithMessage("Cover URL must be a valid HTTP or HTTPS URL.")
                .When(x => !string.IsNullOrWhiteSpace(x.CoverUrl));

            RuleFor(x => x.AvatarPublicId)
                .MaximumLength(255).WithMessage("Avatar public ID cannot exceed 255 characters.")
                .When(x => x.AvatarPublicId is not null);

            RuleFor(x => x.CoverPublicId)
                .MaximumLength(255).WithMessage("Cover public ID cannot exceed 255 characters.")
                .When(x => x.CoverPublicId is not null);
        }

        private static bool BeValidHttpUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return true;
            }

            if (Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
            {
                return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
            }

            return false;
        }
    }
}
