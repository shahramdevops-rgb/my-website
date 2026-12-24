using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Common.Paging;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Application.Projects;

/// <summary>
/// Which projects are watched, and what the last check said (P6-T8). Watched = has a health URL and is not archived:
/// that a finished project no longer answers is no news.
/// </summary>
public sealed class ProjectHealthService(IAppDbContext db, IProjectHealth health)
{
    private IQueryable<Project> Watched =>
        db.Projects.AsNoTracking().Where(project => project.HealthUrl != null && project.Status != ProjectStatus.Archived);

    /// <summary>The live status of one language's watched projects.</summary>
    public async Task<IReadOnlyList<ProjectHealthDto>> ListAsync(Language language, CancellationToken ct)
    {
        var projects = await Watched
            .Where(project => project.Language == language)
            .OrderBy(project => project.SortOrder)
            .Take(PageRequest.MaxPageSize)
            .Select(project => new { project.Slug, project.HealthUrl })
            .ToListAsync(ct);

        return
        [
            .. projects.Select(project =>
            {
                var check = health.Find(project.HealthUrl!.OriginalString);
                return new ProjectHealthDto(project.Slug.Value, check?.State ?? ProjectHealthState.Unknown, check?.CheckedAt);
            }),
        ];
    }

    /// <summary>The addresses to check, each once: a project and its translation usually share theirs.</summary>
    public async Task<IReadOnlyList<Uri>> ListUrlsAsync(CancellationToken ct) =>
        await Watched
            .Select(project => project.HealthUrl!)
            .Distinct()
            .OrderBy(url => url)
            .Take(PageRequest.MaxPageSize)
            .ToListAsync(ct);
}
