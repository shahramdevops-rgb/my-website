using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Common.Paging;
using PersonalSite.Application.Common.Results;
using PersonalSite.Application.Media;
using PersonalSite.Application.Resume;
using PersonalSite.Domain.Common;

namespace PersonalSite.Application.Projects;

/// <summary>
/// What visitors read about projects. Every saved project is public: its status says how far it is, there is no
/// draft state. Writes are <see cref="ProjectAdminService"/>'s.
/// </summary>
public sealed class ProjectService(IAppDbContext db, IMarkdownRenderer markdown, ResumeService resume)
{
    /// <summary>One language's projects in the admin's order.</summary>
    public async Task<PagedList<PublicProjectDto>> ListAsync(Language language, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(page);
        var projects = db.Projects.AsNoTracking().Where(project => project.Language == language);
        var total = await projects.CountAsync(ct);

        // The case study itself stays in the database: a card has no use for a text without a size limit.
        var rows = await projects
            .OrderBy(project => project.SortOrder)
            .ThenBy(project => project.CreatedAt)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(project => new
            {
                project.Slug,
                project.Title,
                project.Summary,
                project.Status,
                project.IsFeatured,
                project.LiveUrl,
                project.TechStack,
                Cover = db.MediaFiles
                    .Where(file => file.Id == project.CoverImageId)
                    .Select(file => new CoverRow(file.StorageKey, file.Width, file.Height, file.AltText))
                    .FirstOrDefault(),
                project.StartedOn,
                project.FinishedOn,
                project.DemoKey,
            })
            .ToListAsync(ct);

        return new PagedList<PublicProjectDto>(
            [.. rows.Select(row => new PublicProjectDto(
                row.Slug.Value,
                row.Title,
                row.Summary,
                row.Status,
                row.IsFeatured,
                row.LiveUrl?.OriginalString,
                ToTech(row.TechStack, language),
                ToCover(row.Cover),
                row.StartedOn,
                row.FinishedOn,
                row.DemoKey))],
            page.Page,
            page.PageSize,
            total);
    }

    public async Task<Result<PublicProjectDetailsDto>> GetAsync(Language language, string slug, CancellationToken ct)
    {
        // Not the shape of a slug: no project can have it, so there is nothing to ask the database.
        if (!Slug.TryCreate(slug, out var wanted))
        {
            return ProjectErrors.NotFound;
        }

        var row = await db.Projects
            .AsNoTracking()
            .Where(project => project.Language == language && project.Slug == wanted)
            .Select(project => new
            {
                Project = project,
                Cover = db.MediaFiles
                    .Where(file => file.Id == project.CoverImageId)
                    .Select(file => new CoverRow(file.StorageKey, file.Width, file.Height, file.AltText))
                    .FirstOrDefault(),
                Translations = db.Projects
                    .Where(other => other.TranslationGroup == project.TranslationGroup && other.Language != project.Language)
                    .Select(other => new { other.Language, other.Slug })
                    .ToList(),
            })
            .SingleOrDefaultAsync(ct);

        if (row is null)
        {
            return ProjectErrors.NotFound;
        }

        var project = row.Project;
        return new PublicProjectDetailsDto(
            project.Slug.Value,
            project.Title,
            project.Summary,
            project.BodyHtml,
            markdown.TableOfContents(project.BodyMarkdown),
            project.Status,
            project.LiveUrl?.OriginalString,
            project.SourceUrl?.OriginalString,
            ToTech(project.TechStack, language),
            ToCover(row.Cover),
            project.StartedOn,
            project.FinishedOn,
            project.DemoKey,
            [.. row.Translations.Select(other => new ProjectTranslationDto(other.Language, other.Slug.Value))]);
    }

    // An id the résumé no longer has (removed after the project was saved) is left out: it has no name to show, and a
    // résumé edit must not take a public page down.
    private ProjectTechDto[] ToTech(IReadOnlyList<string> ids, Language language) =>
    [
        .. ids.Select(id => resume.FindTech(language, id))
            .OfType<ResumeTech>()
            .Select(tech => new ProjectTechDto(tech.Id, tech.Name, tech.Category)),
    ];

    // A cover is always an image with a known size: ProjectAdminService accepts no other file.
    private static ProjectCoverDto? ToCover(CoverRow? cover) =>
        cover is { Width: { } width, Height: { } height }
            ? new ProjectCoverDto(MediaService.UrlPrefix + cover.StorageKey, width, height, cover.AltText)
            : null;

    private sealed record CoverRow(string StorageKey, int? Width, int? Height, string? AltText);
}
