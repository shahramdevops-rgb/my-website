using PersonalSite.Domain.Common;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Application.Projects;

/// <summary>A row of the admin's project list.</summary>
public sealed record ProjectListItemDto(
    Guid Id,
    Language Language,
    Guid TranslationGroup,
    string Slug,
    string Title,
    ProjectStatus Status,
    bool IsFeatured,
    int SortOrder,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Everything the admin's edit form needs: the editable fields as <see cref="UpdateProjectCommand"/> takes them,
/// plus what the server derived (rendered HTML, cover URL, sort order, timestamps).
/// </summary>
public sealed record ProjectDetailsDto(
    Guid Id,
    Language Language,
    Guid TranslationGroup,
    string Slug,
    string Title,
    string Summary,
    string BodyMarkdown,
    string BodyHtml,
    ProjectStatus Status,
    bool IsFeatured,
    int SortOrder,
    string? LiveUrl,
    string? SourceUrl,
    string? HealthUrl,
    DemoKey? DemoKey,
    IReadOnlyList<string> TechStack,
    Guid? CoverImageId,
    string? CoverImageUrl,
    DateOnly? StartedOn,
    DateOnly? FinishedOn,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
