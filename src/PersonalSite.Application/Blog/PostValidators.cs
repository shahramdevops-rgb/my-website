using FluentValidation;
using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Common;
using static PersonalSite.Application.Common.Validation.FieldErrorCodes;

namespace PersonalSite.Application.Blog;

/// <summary>
/// The rules for <see cref="IPostFields"/>, mirroring the domain's (<see cref="Post"/>): input is checked here and answered
/// with field errors, so the entity's own guards only ever fire on a bug. Rules that need the database (slug taken, cover
/// exists) are in <see cref="PostAdminService"/>.
/// </summary>
public sealed class PostFieldsValidator : AbstractValidator<IPostFields>
{
    /// <summary>
    /// The rule set for a post that is or was public: it may not lose its excerpt or its text. Only a draft may miss them,
    /// and the input doesn't say which of the two the post is, so the service asks for this set when it applies.
    /// </summary>
    public const string NotDraft = "NotDraft";

    public PostFieldsValidator()
    {
        RuleFor(post => post.Slug).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(Required)
            .Must(slug => Slug.IsValid(slug)).WithErrorCode(InvalidSlug);

        RuleFor(post => post.Title).Cascade(CascadeMode.Stop)
            .Must(HasText).WithErrorCode(Required)
            .Must(title => FitsIn(title, Post.TitleMaxLength)).WithErrorCode(TooLong);

        RuleFor(post => post.Excerpt).Must(excerpt => FitsIn(excerpt, Post.ExcerptMaxLength)).WithErrorCode(TooLong);
        RuleFor(post => post.BodyMarkdown).NotNull().WithErrorCode(Required);
        RuleFor(post => post.GrowthStage).IsInEnum().WithErrorCode(InvalidValue);
        RuleFor(post => post.CoverImageId).NotEqual(Guid.Empty).WithErrorCode(InvalidValue);
        RuleFor(post => post.SeoTitle).Must(title => FitsIn(title, Post.SeoTitleMaxLength)).WithErrorCode(TooLong);
        RuleFor(post => post.SeoDescription).Must(text => FitsIn(text, Post.SeoDescriptionMaxLength)).WithErrorCode(TooLong);

        RuleFor(post => post.Tags).Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode(Required)
            .Must(tags => tags.Count <= Post.TagsMaxCount).WithErrorCode(TooMany)
            // One slug with two names would leave the tag's name to chance.
            .Must(tags => tags.Select(tag => tag?.Slug).Distinct().Count() == tags.Count).WithErrorCode(InvalidValue);
        RuleForEach(post => post.Tags)
            .NotNull().WithErrorCode(Required)
            .SetValidator(new PostTagValidator())
            .When(post => post.Tags is not null);

        RuleSet(NotDraft, () =>
        {
            RuleFor(post => post.Excerpt).Must(HasText).WithErrorCode(Required);
            RuleFor(post => post.BodyMarkdown).Must(HasText).WithErrorCode(Required);
        });
    }

    internal static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value);

    // The entities trim what they store, so spaces around a text don't count.
    internal static bool FitsIn(string? value, int maxLength) => value is null || value.Trim().Length <= maxLength;
}

public sealed class PostTagValidator : AbstractValidator<PostTagDto>
{
    public PostTagValidator()
    {
        RuleFor(tag => tag.Slug).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(Required)
            .Must(slug => Slug.IsValid(slug)).WithErrorCode(InvalidSlug);

        RuleFor(tag => tag.Name).Cascade(CascadeMode.Stop)
            .Must(PostFieldsValidator.HasText).WithErrorCode(Required)
            .Must(name => PostFieldsValidator.FitsIn(name, Tag.NameMaxLength)).WithErrorCode(TooLong);
    }
}

public sealed class CreatePostCommandValidator : AbstractValidator<CreatePostCommand>
{
    public CreatePostCommandValidator()
    {
        Include(new PostFieldsValidator());
        RuleFor(command => command.Language).IsInEnum().WithErrorCode(InvalidValue);
        RuleFor(command => command.TranslationGroup).NotEqual(Guid.Empty).WithErrorCode(InvalidValue);
    }
}

public sealed class UpdatePostCommandValidator : AbstractValidator<UpdatePostCommand>
{
    public UpdatePostCommandValidator() => Include(new PostFieldsValidator());
}
