using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Domain.Assistant;
using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Demos;
using PersonalSite.Domain.Media;
using PersonalSite.Domain.Projects;
using PersonalSite.Domain.Search;
using PersonalSite.Infrastructure.Identity;

namespace PersonalSite.Infrastructure.Persistence;

/// <summary>
/// EF Core unit of work for the whole site. Registered as scoped: one instance per HTTP request,
/// because a DbContext tracks entities and is not thread-safe. Derives from <c>IdentityDbContext</c>, so the
/// Identity tables (users, roles, claims, logins, tokens) live in the same database and migrations as the content.
/// </summary>
public sealed partial class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options), IAppDbContext, IDemoDbContext
{
    /// <summary>Key under <c>ConnectionStrings</c> (env var: <c>ConnectionStrings__Default</c>).</summary>
    public const string ConnectionStringName = "Default";

    // The property names are also the table names (snake_case convention): projects, posts, media_files. One
    // exception: ContentChunks is content_embeddings (ContentChunkConfiguration).
    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Post> Posts => Set<Post>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<MediaFile> MediaFiles => Set<MediaFile>();

    public DbSet<ContentChunk> ContentChunks => Set<ContentChunk>();

    // Written by AssistantBudget only, so not part of IAppDbContext.
    public DbSet<AssistantUsage> AssistantUsage => Set<AssistantUsage>();

    // The live demos (schema demo; table names in DemoConfigurations). Content services never see these: IAppDbContext
    // doesn't have them.
    public DbSet<DemoSandbox> DemoSandboxes => Set<DemoSandbox>();

    public DbSet<CinemaSeat> CinemaSeats => Set<CinemaSeat>();

    public DbSet<GymMember> GymMembers => Set<GymMember>();

    public DbSet<GymLocker> GymLockers => Set<GymLocker>();

    public DbSet<GymCheckIn> GymCheckIns => Set<GymCheckIn>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // First: maps the Identity tables. Configurations below may refine them, never the other way round.
        base.OnModelCreating(builder);

        // pgvector: the type of content_embeddings.embedding. The migration creates the extension, so the image of the
        // database has to bring it (compose.yaml).
        builder.HasPostgresExtension("vector");

        // Picks up every IEntityTypeConfiguration<T> in Persistence/Configurations.
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
