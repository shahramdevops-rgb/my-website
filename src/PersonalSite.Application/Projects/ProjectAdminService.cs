using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Common.Caching;
using PersonalSite.Application.Common.Paging;
using PersonalSite.Application.Common.Results;
using PersonalSite.Application.Media;
using PersonalSite.Application.Search;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Application.Projects;

/// <summary>
/// The admin's project use cases. Every write follows the same order: validate the input (field errors) → check
/// what needs the database (slug free, cover exists) → change the entity through its own methods → save once → tell
/// the front-end which cached data is out of date. A change of the text also goes to the search index, in the background.
/// The Markdown body is rendered here, on save, so reads only ever serve the stored HTML (ADR-005).
/// </summary>
public sealed class ProjectAdminService(
    IAppDbContext db,
    IMarkdownRenderer markdown,
    IFrontendRevalidator frontend,
    ContentIndexJobs index,
    IValidator<CreateProjectCommand> createValidator,
    IValidator<UpdateProjectCommand> updateValidator,
    IValidator<ReorderProjectsCommand> reorderValidator)
{
    /// <summary>All projects, both languages: English first, then Persian, each in the admin's order.</summary>
    public async Task<PagedList<ProjectListItemDto>> ListAsync(PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(page);
        var projects = db.Projects.AsNoTracking();
        var total = await projects.CountAsync(ct);
        var rows = await projects
            .OrderBy(project => project.Language)
            .ThenBy(project => project.SortOrder)
            .ThenBy(project => project.CreatedAt)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(project => new
            {
                project.Id,
                project.Language,
                project.TranslationGroup,
                project.Slug,
                project.Title,
                project.Status,
                project.IsFeatured,
                project.SortOrder,
                project.UpdatedAt,
            })
            .ToListAsync(ct);

        return new PagedList<ProjectListItemDto>(
            [.. rows.Select(row => new ProjectListItemDto(
                row.Id, row.Language, row.TranslationGroup, row.Slug.Value, row.Title, row.Status, row.IsFeatured, row.SortOrder, row.UpdatedAt))],
            page.Page,
            page.PageSize,
            total);
    }

    public async Task<Result<ProjectDetailsDto>> GetAsync(Guid id, CancellationToken ct)
    {
        // The cover's storage key comes along in the same query (a correlated subquery), for its public URL.
        var row = await db.Projects
            .AsNoTracking()
            .Where(project => project.Id == id)
            .Select(project => new
            {
                Project = project,
                CoverKey = db.MediaFiles.Where(file => file.Id == project.CoverImageId).Select(file => file.StorageKey).FirstOrDefault(),
            })
            .SingleOrDefaultAsync(ct);

        return row is null ? ProjectErrors.NotFound : ToDetails(row.Project, row.CoverKey);
    }

    public async Task<Result<ProjectDetailsDto>> CreateAsync(CreateProjectCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await createValidator.ValidateAsync(command, ct) is { IsValid: false } validation)
        {
            return ProjectErrors.Invalid(validation);
        }

        var slug = Slug.Create(command.Slug);
        if (await SlugTakenAsync(command.Language, slug, exceptId: Guid.Empty, ct))
        {
            return ProjectErrors.SlugTaken;
        }

        if (command.TranslationGroup is { } group)
        {
            var languages = await db.Projects.Where(project => project.TranslationGroup == group).Select(project => project.Language).ToListAsync(ct);
            if (languages.Count == 0)
            {
                return ProjectErrors.TranslationGroupNotFound;
            }

            if (languages.Contains(command.Language))
            {
                return ProjectErrors.TranslationExists;
            }
        }

        if (!await IsImageAsync(command.CoverImageId, ct))
        {
            return ProjectErrors.CoverNotFound;
        }

        var project = Project.Create(command.Language, slug, command.Title, command.Summary, command.TranslationGroup);
        Apply(project, command, slug);
        // New projects go to the end of their language's list; the admin moves them into place (ReorderAsync).
        project.Reorder(await NextSortOrderAsync(command.Language, ct));

        db.Projects.Add(project);
        await db.SaveChangesAsync(ct);
        index.Enqueue(ContentIndexJob.ForProject(project.Id));
        await RevalidateAsync(project.Id);
        return await GetAsync(project.Id, ct);
    }

    public async Task<Result<ProjectDetailsDto>> UpdateAsync(Guid id, UpdateProjectCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Not found first: a missing project is a 404 whatever the body says.
        var project = await db.Projects.SingleOrDefaultAsync(project => project.Id == id, ct);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        if (await updateValidator.ValidateAsync(command, ct) is { IsValid: false } validation)
        {
            return ProjectErrors.Invalid(validation);
        }

        var slug = Slug.Create(command.Slug);
        if (await SlugTakenAsync(project.Language, slug, exceptId: project.Id, ct))
        {
            return ProjectErrors.SlugTaken;
        }

        if (!await IsImageAsync(command.CoverImageId, ct))
        {
            return ProjectErrors.CoverNotFound;
        }

        Apply(project, command, slug);
        await db.SaveChangesAsync(ct);
        index.Enqueue(ContentIndexJob.ForProject(project.Id));
        await RevalidateAsync(project.Id);
        return await GetAsync(project.Id, ct);
    }

    /// <summary>
    /// Sets the order of one language's projects. The list must name exactly the projects that exist now: a project
    /// added or deleted in another tab since the list was loaded means the admin ordered something else than what
    /// is there, so nothing is saved.
    /// </summary>
    public async Task<Result> ReorderAsync(ReorderProjectsCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await reorderValidator.ValidateAsync(command, ct) is { IsValid: false } validation)
        {
            return ProjectErrors.Invalid(validation);
        }

        var projects = await db.Projects.Where(project => project.Language == command.Language).ToDictionaryAsync(project => project.Id, ct);
        if (projects.Count != command.Ids.Count || !command.Ids.All(projects.ContainsKey))
        {
            return ProjectErrors.OrderOutdated;
        }

        // EF only writes the rows whose position really changed, all in one transaction.
        for (var position = 0; position < command.Ids.Count; position++)
        {
            projects[command.Ids[position]].Reorder(position);
        }

        await db.SaveChangesAsync(ct);
        await frontend.RevalidateAsync(CacheTags.Projects);
        return Result.Success;
    }

    /// <summary>Puts a project on the home page or takes it off. An archived project can't go there.</summary>
    public async Task<Result> SetFeaturedAsync(Guid id, FeatureProjectCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        var project = await db.Projects.SingleOrDefaultAsync(project => project.Id == id, ct);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        if (command.IsFeatured && project.Status == ProjectStatus.Archived)
        {
            return ProjectErrors.FeaturedArchived;
        }

        SetFeatured(project, command.IsFeatured);
        await db.SaveChangesAsync(ct);
        await RevalidateAsync(project.Id);
        return Result.Success;
    }

    /// <summary>Deletes the project (its translations stay). Its cover image stays in the media library.</summary>
    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        var deleted = await db.Projects.Where(project => project.Id == id).ExecuteDeleteAsync(ct);
        if (deleted == 0)
        {
            return ProjectErrors.NotFound;
        }

        index.Enqueue(ContentIndexJob.ForProject(id));
        await RevalidateAsync(id);
        return Result.Success;
    }

    // Lists show a project's title, status and cover, and its translation's page links to it: hence both tags.
    private Task RevalidateAsync(Guid id) => frontend.RevalidateAsync(CacheTags.Projects, CacheTags.Project(id));

    private void Apply(Project project, IProjectFields fields, Slug slug)
    {
        project.ChangeSlug(slug);
        project.UpdateDetails(fields.Title, fields.Summary);
        project.SetBody(fields.BodyMarkdown, markdown.Render(fields.BodyMarkdown).Html);
        project.SetLinks(ToUri(fields.LiveUrl), ToUri(fields.SourceUrl), ToUri(fields.HealthUrl));
        project.SetDemo(fields.DemoKey);
        project.SetTechStack(fields.TechStack);
        project.SetCoverImage(fields.CoverImageId);
        project.SetPeriod(fields.StartedOn, fields.FinishedOn);

        // Status before featuring: Archive() also unfeatures, and an archived project can't be featured (validated).
        switch (fields.Status)
        {
            case ProjectStatus.Live:
                project.MarkLive();
                break;
            case ProjectStatus.InProgress:
                project.MarkInProgress();
                break;
            case ProjectStatus.Archived:
                project.Archive();
                break;
        }

        SetFeatured(project, fields.IsFeatured);
    }

    private static void SetFeatured(Project project, bool isFeatured)
    {
        if (isFeatured)
        {
            project.Feature();
        }
        else
        {
            project.Unfeature();
        }
    }

    // A friendly answer for the usual case. Two saves racing for one slug still can't both win: the unique index
    // (language, slug) refuses the second, which then fails as an unexpected error (one admin makes that unlikely).
    private Task<bool> SlugTakenAsync(Language language, Slug slug, Guid exceptId, CancellationToken ct) =>
        db.Projects.AnyAsync(project => project.Language == language && project.Slug == slug && project.Id != exceptId, ct);

    // No cover is fine; a cover must be an uploaded image (a media file with dimensions).
    private async Task<bool> IsImageAsync(Guid? mediaFileId, CancellationToken ct) =>
        mediaFileId is not { } id || await db.MediaFiles.AnyAsync(file => file.Id == id && file.Width != null, ct);

    private async Task<int> NextSortOrderAsync(Language language, CancellationToken ct) =>
        (await db.Projects.Where(project => project.Language == language).MaxAsync(project => (int?)project.SortOrder, ct) ?? -1) + 1;

    private static Uri? ToUri(string? value) => string.IsNullOrWhiteSpace(value) ? null : new Uri(value, UriKind.Absolute);

    private static ProjectDetailsDto ToDetails(Project project, string? coverKey) => new(
        project.Id,
        project.Language,
        project.TranslationGroup,
        project.Slug.Value,
        project.Title,
        project.Summary,
        project.BodyMarkdown,
        project.BodyHtml,
        project.Status,
        project.IsFeatured,
        project.SortOrder,
        project.LiveUrl?.OriginalString,
        project.SourceUrl?.OriginalString,
        project.HealthUrl?.OriginalString,
        project.DemoKey,
        project.TechStack,
        project.CoverImageId,
        coverKey is null ? null : MediaService.UrlPrefix + coverKey,
        project.StartedOn,
        project.FinishedOn,
        project.CreatedAt,
        project.UpdatedAt);
}
