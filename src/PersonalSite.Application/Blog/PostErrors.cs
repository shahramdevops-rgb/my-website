using FluentValidation.Results;
using PersonalSite.Application.Common.Results;
using PersonalSite.Application.Common.Validation;
using PersonalSite.Domain.Blog;

namespace PersonalSite.Application.Blog;

/// <summary>Expected failures of the post admin. The codes are part of the API contract.</summary>
public static class PostErrors
{
    public static readonly Error NotFound = new("post.not_found", "No such post.", ErrorKind.NotFound);

    public static readonly Error SlugTaken =
        new Error("post.slug_taken", "Another post in this language already uses this slug.", ErrorKind.Conflict)
            .ForField("slug", FieldErrorCodes.Taken);

    public static readonly Error TranslationExists =
        new Error("post.translation_exists", "This post already has a translation in this language.", ErrorKind.Conflict)
            .ForField("language", FieldErrorCodes.Exists);

    public static readonly Error TranslationGroupNotFound =
        new Error("post.translation_group_not_found", "No post has this translation group.", ErrorKind.Validation)
            .ForField("translationGroup", FieldErrorCodes.NotFound);

    public static readonly Error CoverNotFound =
        new Error("post.cover_not_found", "The cover is not an uploaded image.", ErrorKind.Validation)
            .ForField("coverImageId", FieldErrorCodes.NotFound);

    public static readonly Error DraftNotArchivable = new(
        "post.draft_not_archivable", "Only a post that was public can be archived; a draft nobody needs is deleted.", ErrorKind.Conflict);

    public static Error Invalid(ValidationResult validation) =>
        validation.ToError("post.invalid", "Some fields of the post are invalid.");

    /// <summary>The saved post misses something a public one needs (<see cref="Post.IsComplete"/>); names what.</summary>
    public static Error Incomplete(Post post)
    {
        ArgumentNullException.ThrowIfNull(post);
        (string Field, string Value)[] needed = [("excerpt", post.Excerpt), ("bodyMarkdown", post.BodyMarkdown)];
        return new Error(
            "post.incomplete",
            "A post needs an excerpt and a text before it is published.",
            ErrorKind.Conflict,
            needed.Where(item => string.IsNullOrWhiteSpace(item.Value)).ToDictionary(item => item.Field, _ => new[] { FieldErrorCodes.Required }));
    }
}
