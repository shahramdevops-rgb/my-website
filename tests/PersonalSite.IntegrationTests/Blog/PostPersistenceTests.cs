using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Media;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Blog;

/// <summary>
/// The posts, tags and post_tags tables (P7-T2) on real PostgreSQL. Every test uses its own slugs, so the shared database
/// needs no cleanup between tests.
/// </summary>
public sealed class PostPersistenceTests(WebAppFactory factory)
{
    private static readonly DateTimeOffset _published = new(2026, 12, 21, 9, 30, 0, TimeSpan.Zero);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Save_PostWithEveryField_ReadsBackTheSameValues()
    {
        var cover = MediaFile.Create($"test/{Guid.NewGuid():N}.webp", "cover.webp", "image/webp", 48_213, 1200, 630);
        var (dotnet, caching) = (NewTag(Language.Fa), NewTag(Language.Fa));
        var post = NewPost(Language.Fa);
        post.SetBody("## چرا؟", "<h2>چرا؟</h2>", 7);
        post.SetCoverImage(cover.Id);
        post.SetSeo("Caching in .NET", "How a cache works.");
        post.SetGrowthStage(GrowthStage.Evergreen);
        post.SetAllowComments(false);
        post.SetTags([dotnet, caching]);
        post.Publish(_published);
        await SaveAsync(cover, post);

        await using var scope = factory.Services.CreateAsyncScope();
        var saved = await Db(scope).Posts.AsNoTracking().Include(p => p.Tags).SingleAsync(p => p.Id == post.Id, Ct);

        saved.Language.ShouldBe(Language.Fa);
        saved.TranslationGroup.ShouldBe(post.TranslationGroup);
        saved.Slug.ShouldBe(post.Slug);
        saved.Title.ShouldBe(post.Title);
        saved.Excerpt.ShouldBe(post.Excerpt);
        saved.BodyMarkdown.ShouldBe("## چرا؟");
        saved.BodyHtml.ShouldBe("<h2>چرا؟</h2>");
        saved.ReadingMinutes.ShouldBe(7);
        saved.CoverImageId.ShouldBe(cover.Id);
        saved.Status.ShouldBe(PostStatus.Published);
        saved.GrowthStage.ShouldBe(GrowthStage.Evergreen);
        saved.PublishedAt.ShouldBe(_published);
        saved.SeoTitle.ShouldBe("Caching in .NET");
        saved.SeoDescription.ShouldBe("How a cache works.");
        saved.AllowComments.ShouldBeFalse();
        saved.Tags.Select(tag => tag.Slug).ShouldBe([dotnet.Slug, caching.Slug], ignoreOrder: true);
        saved.CreatedAt.ShouldNotBe(default);
        saved.UpdatedAt.ShouldBe(saved.CreatedAt);
    }

    [Fact]
    public async Task Save_Post_StoresLanguageAndEnumsAsReadableText()
    {
        var post = NewPost(Language.En);
        await SaveAsync(post);

        await using var scope = factory.Services.CreateAsyncScope();
        var row = await Db(scope).Database
            .SqlQuery<string>($"SELECT language || ' ' || status || ' ' || growth_stage AS \"Value\" FROM posts WHERE id = {post.Id}")
            .SingleAsync(Ct);

        row.ShouldBe("en Draft Seedling");
    }

    [Fact]
    public async Task SetTags_OnASavedPost_KeepsAddsAndRemoves()
    {
        var (kept, removed, added) = (NewTag(Language.En), NewTag(Language.En), NewTag(Language.En));
        var post = NewPost(Language.En);
        post.SetTags([kept, removed]);
        await SaveAsync(post, added);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = Db(scope);
            var saved = await db.Posts.Include(p => p.Tags).SingleAsync(p => p.Id == post.Id, Ct);
            saved.SetTags(await db.Tags.Where(tag => tag.Id == kept.Id || tag.Id == added.Id).ToListAsync(Ct));

            // One pair out and one in: the pair that stays is neither deleted nor written again.
            (await db.SaveChangesAsync(Ct)).ShouldBe(2);
        }

        await using var check = factory.Services.CreateAsyncScope();
        var tags = await Db(check).Posts.Where(p => p.Id == post.Id).SelectMany(p => p.Tags).Select(tag => tag.Id).ToListAsync(Ct);
        tags.ShouldBe([kept.Id, added.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task Save_SameSlugInSameLanguage_ViolatesUniqueIndex()
    {
        var first = NewPost(Language.En);
        await SaveAsync(first);

        var error = await ShouldFailAsync(() => SaveAsync(Post.Create(Language.En, first.Slug, "Other")));

        error.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        error.ConstraintName.ShouldBe("ix_posts_language_slug");
    }

    [Fact]
    public async Task Save_TranslationWithSameSlug_SucceedsOncePerLanguage()
    {
        var persian = NewPost(Language.Fa);
        await SaveAsync(persian, Post.Create(Language.En, persian.Slug, "Caching", translationGroup: persian.TranslationGroup));

        var error = await ShouldFailAsync(() =>
            SaveAsync(Post.Create(Language.En, UniqueSlug(), "Caching again", translationGroup: persian.TranslationGroup)));

        error.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        error.ConstraintName.ShouldBe("ix_posts_translation_group_language");
    }

    [Fact]
    public async Task Save_SameTagInBothLanguages_SucceedsOncePerLanguage()
    {
        var persian = NewTag(Language.Fa);
        await SaveAsync(persian, Tag.Create(Language.En, persian.Slug, "Caching"));

        var error = await ShouldFailAsync(() => SaveAsync(Tag.Create(Language.Fa, persian.Slug, "Other")));

        error.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        error.ConstraintName.ShouldBe("ix_tags_language_slug");
    }

    [Fact]
    public async Task Update_PublishingBySqlWithoutADate_ViolatesCheckConstraint()
    {
        var post = NewPost(Language.En);
        await SaveAsync(post);

        var error = await ShouldFailAsync(async () =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            await Db(scope).Database.ExecuteSqlAsync($"UPDATE posts SET status = 'Published' WHERE id = {post.Id}", Ct);
        });

        error.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
        error.ConstraintName.ShouldBe("ck_posts_published_at");
    }

    [Fact]
    public async Task Delete_Post_KeepsItsTags()
    {
        var tag = NewTag(Language.En);
        var post = NewPost(Language.En);
        post.SetTags([tag]);
        await SaveAsync(post);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = Db(scope);
        (await db.Posts.Where(p => p.Id == post.Id).ExecuteDeleteAsync(Ct)).ShouldBe(1);

        (await db.Tags.CountAsync(t => t.Id == tag.Id, Ct)).ShouldBe(1);
        (await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM post_tags WHERE tag_id = {tag.Id}").SingleAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Delete_TagInUse_IsRefused()
    {
        var tag = NewTag(Language.En);
        var post = NewPost(Language.En);
        post.SetTags([tag]);
        await SaveAsync(post);

        var error = await ShouldFailAsync(async () =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            await Db(scope).Tags.Where(t => t.Id == tag.Id).ExecuteDeleteAsync(Ct);
        });

        error.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
        error.ConstraintName.ShouldBe("fk_post_tags_tags_tag_id");
    }

    private static AppDbContext Db(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<AppDbContext>();

    private static Slug UniqueSlug() => Slug.Create($"test-{Guid.NewGuid():N}");

    private static Tag NewTag(Language language) => Tag.Create(language, UniqueSlug(), "Caching");

    private static Post NewPost(Language language)
    {
        var post = Post.Create(language, UniqueSlug(), "Caching", "Why caches lie.");
        post.SetBody("Text.", "<p>Text.</p>", 1);
        return post;
    }

    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = Db(scope);
        db.AddRange(entities);
        await db.SaveChangesAsync(Ct);
    }

    // SaveChanges wraps the server's error in a DbUpdateException; ExecuteDelete and raw SQL throw it directly.
    private static async Task<PostgresException> ShouldFailAsync(Func<Task> action)
    {
        var error = await Should.ThrowAsync<Exception>(action);
        return (error as PostgresException ?? error.InnerException as PostgresException).ShouldNotBeNull();
    }
}
