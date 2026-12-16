using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="UpsertPushSubscriptionRequest"/> payloads.
    /// </summary>
    public class UpsertPushSubscriptionRequestValidator : AbstractValidator<UpsertPushSubscriptionRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="UpsertPushSubscriptionRequestValidator"/> class.
        /// </summary>
        public UpsertPushSubscriptionRequestValidator()
        {
            RuleFor(x => x.Endpoint)
                .NotEmpty().WithMessage("Push endpoint is required.")
                .MaximumLength(1024).WithMessage("Push endpoint must not exceed 1024 characters.")
                .Must(BeValidHttpsUrl).WithMessage("Push endpoint must be a valid HTTPS URL.");

            RuleFor(x => x.P256dh)
                .NotEmpty().WithMessage("P256dh key is required.")
                .MaximumLength(256).WithMessage("P256dh key must not exceed 256 characters.");

            RuleFor(x => x.Auth)
                .NotEmpty().WithMessage("Auth secret is required.")
                .MaximumLength(128).WithMessage("Auth secret must not exceed 128 characters.");
        }

        private static bool BeValidHttpsUrl(string? endpoint)
        {
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                return false;
            }

            return Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out var uri)
                && uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        }
    }
}
