using FluentValidation;
using PersonalSite.Application.Resume;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Projects;
using static PersonalSite.Application.Common.Validation.FieldErrorCodes;

namespace PersonalSite.Application.Projects;

/// <summary>
/// The rules for <see cref="IProjectFields"/>, mirroring the domain's (<see cref="Project"/>): input is checked
/// here and answered with field errors, so the entity's own guards only ever fire on a bug. Rules that need the
/// database (slug taken, cover exists) are in <see cref="ProjectAdminService"/>.
/// </summary>
public sealed class ProjectFieldsValidator : AbstractValidator<IProjectFields>
{
    public ProjectFieldsValidator(ResumeService resume)
    {
        ArgumentNullException.ThrowIfNull(resume);

        RuleFor(project => project.Slug).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(Required)
            .Must(slug => Slug.IsValid(slug)).WithErrorCode(InvalidSlug);

        RuleFor(project => project.Title).Cascade(CascadeMode.Stop)
            .Must(HasText).WithErrorCode(Required)
            .Must(title => title.Trim().Length <= Project.TitleMaxLength).WithErrorCode(TooLong);

        RuleFor(project => project.Summary).Cascade(CascadeMode.Stop)
            .Must(HasText).WithErrorCode(Required)
            .Must(summary => summary.Trim().Length <= Project.SummaryMaxLength).WithErrorCode(TooLong);

        RuleFor(project => project.BodyMarkdown).NotNull().WithErrorCode(Required);
        RuleFor(project => project.Status).IsInEnum().WithErrorCode(InvalidValue);
        RuleFor(project => project.DemoKey).IsInEnum().WithErrorCode(InvalidValue);

        RuleFor(project => project.LiveUrl).Must(url => IsWebUrl(url, httpsOnly: false)).WithErrorCode(InvalidUrl)
            .When(project => HasText(project.LiveUrl));
        RuleFor(project => project.SourceUrl).Must(url => IsWebUrl(url, httpsOnly: false)).WithErrorCode(InvalidUrl)
            .When(project => HasText(project.SourceUrl));
        // The server polls the health URL (P6-T8): https only, so the answer can't be read or changed in transit.
        RuleFor(project => project.HealthUrl).Cascade(CascadeMode.Stop)
            .Must(url => IsWebUrl(url, httpsOnly: false)).WithErrorCode(InvalidUrl)
            .Must(url => IsWebUrl(url, httpsOnly: true)).WithErrorCode(HttpsRequired)
            .When(project => HasText(project.HealthUrl));

        RuleFor(project => project.TechStack).Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode(Required)
            .Must(ids => ids.Count <= Project.TechStackMaxCount).WithErrorCode(TooMany);
        // Ids, not names (ADR-013): only what the résumé lists, so a keyboard key can find its projects.
        RuleForEach(project => project.TechStack)
            .Must(id => id is not null && resume.IsTechId(id)).WithErrorCode(UnknownTech)
            .When(project => project.TechStack is not null);

        RuleFor(project => project.IsFeatured)
            .Must((project, featured) => !featured || project.Status != ProjectStatus.Archived).WithErrorCode(FeaturedArchived);

        RuleFor(project => project.FinishedOn)
            .Must((project, finished) => project.StartedOn is null || finished is null || project.StartedOn <= finished)
            .WithErrorCode(PeriodReversed);

        RuleFor(project => project.CoverImageId).NotEqual(Guid.Empty).WithErrorCode(InvalidValue);
    }

    private static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value);

    // The domain's rule (Guard.WebUrl) as a yes/no: absolute http(s), no user info, at most UrlMaxLength characters.
    // The scheme is checked, not just "absolute": on Linux "/path" parses as an absolute file: URI.
    private static bool IsWebUrl(string? value, bool httpsOnly) =>
        value is { Length: <= Project.UrlMaxLength }
        && Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || (!httpsOnly && uri.Scheme == Uri.UriSchemeHttp))
        && uri.UserInfo.Length == 0;
}

public sealed class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator(ResumeService resume)
    {
        Include(new ProjectFieldsValidator(resume));
        RuleFor(command => command.Language).IsInEnum().WithErrorCode(InvalidValue);
        RuleFor(command => command.TranslationGroup).NotEqual(Guid.Empty).WithErrorCode(InvalidValue);
    }
}

public sealed class UpdateProjectCommandValidator : AbstractValidator<UpdateProjectCommand>
{
    public UpdateProjectCommandValidator(ResumeService resume) => Include(new ProjectFieldsValidator(resume));
}

/// <summary>The shape of an order: known language, ids given and each once. Which ids is checked against the database.</summary>
public sealed class ReorderProjectsCommandValidator : AbstractValidator<ReorderProjectsCommand>
{
    public ReorderProjectsCommandValidator()
    {
        RuleFor(command => command.Language).IsInEnum().WithErrorCode(InvalidValue);
        RuleFor(command => command.Ids).Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode(Required)
            .Must(ids => ids.Distinct().Count() == ids.Count).WithErrorCode(InvalidValue);
    }
}
