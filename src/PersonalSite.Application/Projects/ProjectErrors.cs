using FluentValidation.Results;
using PersonalSite.Application.Common.Results;
using PersonalSite.Application.Common.Validation;

namespace PersonalSite.Application.Projects;

/// <summary>Expected failures of the project admin. The codes are part of the API contract.</summary>
public static class ProjectErrors
{
    public static readonly Error NotFound = new("project.not_found", "No such project.", ErrorKind.NotFound);

    public static readonly Error SlugTaken =
        new Error("project.slug_taken", "Another project in this language already uses this slug.", ErrorKind.Conflict)
            .ForField("slug", FieldErrorCodes.Taken);

    public static readonly Error TranslationExists =
        new Error("project.translation_exists", "This project already has a translation in this language.", ErrorKind.Conflict)
            .ForField("language", FieldErrorCodes.Exists);

    public static readonly Error TranslationGroupNotFound =
        new Error("project.translation_group_not_found", "No project has this translation group.", ErrorKind.Validation)
            .ForField("translationGroup", FieldErrorCodes.NotFound);

    public static readonly Error CoverNotFound =
        new Error("project.cover_not_found", "The cover is not an uploaded image.", ErrorKind.Validation)
            .ForField("coverImageId", FieldErrorCodes.NotFound);

    public static readonly Error FeaturedArchived =
        new Error("project.featured_archived", "An archived project cannot be featured.", ErrorKind.Validation)
            .ForField("isFeatured", FieldErrorCodes.FeaturedArchived);

    public static readonly Error OrderOutdated = new(
        "project.order_outdated", "The order does not list exactly the projects of this language; load the list again.", ErrorKind.Conflict);

    public static Error Invalid(ValidationResult validation) =>
        validation.ToError("project.invalid", "Some fields of the project are invalid.");
}
