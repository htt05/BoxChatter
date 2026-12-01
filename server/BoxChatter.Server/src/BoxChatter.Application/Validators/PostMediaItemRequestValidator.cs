using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates individual <see cref="PostMediaItemRequest"/> attachments.
    /// </summary>
    public class PostMediaItemRequestValidator : AbstractValidator<PostMediaItemRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PostMediaItemRequestValidator"/> class.
        /// </summary>
        public PostMediaItemRequestValidator()
        {
            RuleFor(x => x.Url)
                .NotEmpty()
                .WithMessage("Media URL is required.")
                .MaximumLength(500)
                .WithMessage("Media URL must not exceed 500 characters.")
                .Must(BeValidHttpUrl)
                .WithMessage("Media URL must be a valid HTTP or HTTPS URL.");

            RuleFor(x => x.PublicId)
                .NotEmpty()
                .When(x => !x.Id.HasValue)
                .WithMessage("Media PublicId is required.");

            RuleFor(x => x.PublicId)
                .MaximumLength(255)
                .WithMessage("Media PublicId must not exceed 255 characters.");

            RuleFor(x => x.MediaType)
                .IsInEnum()
                .WithMessage("Invalid media type.");

            RuleFor(x => x.SortOrder)
                .InclusiveBetween(0, 9)
                .WithMessage("Media sort order must be between 0 and 9.");
        }

        private static bool BeValidHttpUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }

            return Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
