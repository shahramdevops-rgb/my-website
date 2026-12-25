using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Resume;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Application.Projects;

/// <summary>
/// A project as a visitor's card shows it. Never the admin's fields: no health URL, ids or Markdown source.
/// </summary>
public sealed record PublicProjectDto(
    string Slug,
    string Title,
    string Summary,
    ProjectStatus Status,
    bool IsFeatured,
    string? LiveUrl,
    IReadOnlyList<ProjectTechDto> TechStack,
    ProjectCoverDto? Cover,
    DateOnly? StartedOn,
    DateOnly? FinishedOn,
    DemoKey? DemoKey);

/// <summary>
/// The case-study page: the card's fields plus the text. <c>TableOfContents</c> lists the headings with the ids they
/// have in <c>BodyHtml</c>; <c>Translations</c> says where the same project is in other languages.
/// </summary>
public sealed record PublicProjectDetailsDto(
    string Slug,
    string Title,
    string Summary,
    string BodyHtml,
    IReadOnlyList<TocEntry> TableOfContents,
    ProjectStatus Status,
    string? LiveUrl,
    string? SourceUrl,
    IReadOnlyList<ProjectTechDto> TechStack,
    ProjectCoverDto? Cover,
    DateOnly? StartedOn,
    DateOnly? FinishedOn,
    DemoKey? DemoKey,
    IReadOnlyList<ProjectTranslationDto> Translations);

/// <summary>A technology of the project, with its name and category from the résumé (ADR-013).</summary>
public sealed record ProjectTechDto(string Id, string Name, TechCategory Category);

/// <summary>The cover image. Its size lets the page reserve the space before the image has loaded.</summary>
public sealed record ProjectCoverDto(string Url, int Width, int Height, string? AltText);

public sealed record ProjectTranslationDto(Language Language, string Slug);
