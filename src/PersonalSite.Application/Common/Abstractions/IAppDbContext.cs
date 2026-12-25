using Microsoft.EntityFrameworkCore;
using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Media;
using PersonalSite.Domain.Projects;
using PersonalSite.Domain.Search;

namespace PersonalSite.Application.Common.Abstractions;

/// <summary>
/// The database as Application services see it (ADR-004: no repositories, the DbContext already is one).
/// Implemented by <c>AppDbContext</c> in Infrastructure. Each feature adds its <c>DbSet&lt;T&gt;</c> here.
/// </summary>
public interface IAppDbContext
{
    DbSet<Project> Projects { get; }

    DbSet<Post> Posts { get; }

    DbSet<Tag> Tags { get; }

    DbSet<MediaFile> MediaFiles { get; }

    DbSet<ContentChunk> ContentChunks { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
