using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Resume;
using PersonalSite.Domain.Search;

namespace PersonalSite.Application.Search;

/// <summary>Every project (all of them are public): its summary with its technologies, then the case study by section.</summary>
public sealed class ProjectContentSource(IAppDbContext db, IMarkdownRenderer markdown, ResumeService resume) : IContentSource
{
    public ContentOwnerType OwnerType => ContentOwnerType.Project;

    public async Task<IReadOnlyList<ContentDocument>> ReadAsync(string? ownerKey, CancellationToken ct)
    {
        var projects = db.Projects.AsNoTracking();
        if (ownerKey is not null)
        {
            var id = Guid.Parse(ownerKey);
            projects = projects.Where(project => project.Id == id);
        }

        var rows = await projects
            .OrderBy(project => project.Id)
            .Select(project => new
            {
                project.Id,
                project.Language,
                project.Slug,
                project.Title,
                project.Summary,
                project.TechStack,
                project.BodyMarkdown,
            })
            .ToListAsync(ct);

        return
        [
            .. rows.Select(row =>
            {
                // An id the résumé no longer has is left out, as on the project's page.
                var technologies = row.TechStack.Select(id => resume.FindTech(row.Language, id)?.Name).OfType<string>();
                var overview = new ContentSection(Heading: null, Anchor: null, $"{row.Summary}\n{string.Join(", ", technologies)}");
                var body = markdown.Sections(row.BodyMarkdown)
                    .Select(section => new ContentSection(section.Heading, section.Id, section.Text));

                return new ContentDocument(
                    ContentOwnerType.Project,
                    row.Id.ToString(),
                    row.Language,
                    row.Title,
                    $"/projects/{row.Slug.Value}",
                    [overview, .. body]);
            }),
        ];
    }
}
