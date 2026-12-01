using BoxChatter.Application.Models.Requests;
using FluentValidation;

namespace BoxChatter.Application.Validators
{
    /// <summary>
    /// Validates <see cref="CreatePostRequest"/> payloads.
    /// </summary>
    public class CreatePostRequestValidator : AbstractValidator<CreatePostRequest>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CreatePostRequestValidator"/> class.
        /// </summary>
        public CreatePostRequestValidator()
        {
            RuleFor(x => x.Content)
                .MaximumLength(5000)
                .WithMessage("Post content must not exceed 5000 characters.");

            RuleFor(x => x.Privacy)
                .IsInEnum()
                .WithMessage("Invalid post privacy value.");

            RuleFor(x => x.MediaItems)
                .NotNull()
                .WithMessage("MediaItems cannot be null.")
                .Must(items => items.Count <= 10)
                .WithMessage("A post can contain at most 10 media items.");

            RuleFor(x => x)
                .Must(x => !string.IsNullOrWhiteSpace(x.Content) || (x.MediaItems is { Count: > 0 }))
                .WithMessage("Post must contain text content or at least one media item.");

            RuleForEach(x => x.MediaItems)
                .SetValidator(new PostMediaItemRequestValidator());
        }
    }
}
