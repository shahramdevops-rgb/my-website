using PersonalSite.Domain.Common;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Application.Projects;

/// <summary>
/// The fields the admin edits on a project, the same for create and update. Links are strings, not <see cref="Uri"/>:
/// the validator then reports a bad link as a field error instead of the request failing to bind. An empty link is
/// no link. <see cref="BodyMarkdown"/> is rendered to HTML on save (ADR-005).
/// </summary>
public interface IProjectFields
{
    string Slug { get; }

    string Title { get; }

    string Summary { get; }

    string BodyMarkdown { get; }

    ProjectStatus Status { get; }

    bool IsFeatured { get; }

    string? LiveUrl { get; }

    string? SourceUrl { get; }

    string? HealthUrl { get; }

    DemoKey? DemoKey { get; }

    /// <summary>Résumé tech ids (<c>dotnet</c>, <c>postgresql</c>), in display order.</summary>
    IReadOnlyList<string> TechStack { get; }

    /// <summary>An uploaded image (<c>POST /api/admin/media</c>), or null for none.</summary>
    Guid? CoverImageId { get; }

    DateOnly? StartedOn { get; }

    DateOnly? FinishedOn { get; }
}

/// <summary>
/// A new project. Pass <paramref name="TranslationGroup"/> of an existing project to add its translation in
/// <paramref name="Language"/>; leave it null for a new project. Language and group never change afterwards.
/// </summary>
public sealed record CreateProjectCommand(
    Language Language,
    Guid? TranslationGroup,
    string Slug,
    string Title,
    string Summary,
    string BodyMarkdown,
    ProjectStatus Status,
    bool IsFeatured,
    string? LiveUrl,
    string? SourceUrl,
    string? HealthUrl,
    DemoKey? DemoKey,
    IReadOnlyList<string> TechStack,
    Guid? CoverImageId,
    DateOnly? StartedOn,
    DateOnly? FinishedOn) : IProjectFields;

/// <summary>
/// The new order of one language's projects: every project of that language, first to last. The whole list, not
/// "move this one up", so two open tabs can't mix their moves into an order nobody chose.
/// </summary>
public sealed record ReorderProjectsCommand(Language Language, IReadOnlyList<Guid> Ids);

/// <summary>Puts a project on the home page or takes it off, without sending the whole project.</summary>
public sealed record FeatureProjectCommand(bool IsFeatured);

/// <summary>Replaces every editable field of an existing project (a PUT: the form sends the whole project).</summary>
public sealed record UpdateProjectCommand(
    string Slug,
    string Title,
    string Summary,
    string BodyMarkdown,
    ProjectStatus Status,
    bool IsFeatured,
    string? LiveUrl,
    string? SourceUrl,
    string? HealthUrl,
    DemoKey? DemoKey,
    IReadOnlyList<string> TechStack,
    Guid? CoverImageId,
    DateOnly? StartedOn,
    DateOnly? FinishedOn) : IProjectFields;
