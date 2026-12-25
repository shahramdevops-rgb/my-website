using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Application.Blog;
using PersonalSite.Application.Common.Paging;
using PersonalSite.Application.Common.Results;
using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Media;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.IntegrationTests.Infrastructure;
using PersonalSite.IntegrationTests.Projects;

namespace PersonalSite.IntegrationTests.Blog;

/// <summary>
/// The post admin use cases (P7-T3) on real PostgreSQL. Each test makes its own slugs and titles, so tests running at the
/// same time on the shared database never collide.
/// </summary>
public sealed class PostAdminServiceTests(WebAppFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_ValidCommand_SavesADraftWithRenderedSafeBody()
    {
        var cover = await SaveImageAsync();
        var tag = new PostTagDto(UniqueSlug(), "Caching");
        var command = NewCommand(Language.En) with
        {
            BodyMarkdown = "## Why\n\nCaches lie. <script>alert(1)</script>",
            GrowthStage = GrowthStage.Budding,
            Tags = [tag],
            CoverImageId = cover.Id,
            SeoTitle = "Caching in .NET",
            SeoDescription = "  ",
            AllowComments = false,
        };

        var post = (await CreateAsync(command)).ShouldSucceed();

        post.Status.ShouldBe(PostStatus.Draft);
        post.PublishedAt.ShouldBeNull();
        post.Slug.ShouldBe(command.Slug);
        post.BodyMarkdown.ShouldBe(command.BodyMarkdown);
        post.BodyHtml.ShouldContain("<h2 id=\"why\" dir=\"auto\">Why</h2>");
        post.BodyHtml.ShouldNotContain("<script");
        post.ReadingMinutes.ShouldBe(1);
        post.GrowthStage.ShouldBe(GrowthStage.Budding);
        post.Tags.ShouldBe([tag]);
        post.CoverImageUrl.ShouldBe("/media/" + cover.StorageKey);
        post.SeoTitle.ShouldBe("Caching in .NET");
        post.SeoDescription.ShouldBeNull();
        post.AllowComments.ShouldBeFalse();
        await using var scope = factory.Services.CreateAsyncScope();
        (await Service(scope).GetAsync(post.Id, Ct)).ShouldSucceed().ShouldBeEquivalentTo(post);
    }

    [Fact]
    public async Task Create_WithoutExcerptAndText_SavesTheUnfinishedDraft()
    {
        var post = (await CreateAsync(NewCommand(Language.Fa) with { Excerpt = "", BodyMarkdown = "" })).ShouldSucceed();

        post.Excerpt.ShouldBeEmpty();
        post.ReadingMinutes.ShouldBe(0);
    }

    [Fact]
    public async Task Create_SameSlugInSameLanguage_ReturnsSlugTaken()
    {
        var first = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();

        var error = (await CreateAsync(NewCommand(Language.En) with { Slug = first.Slug })).ShouldFail();

        error.Code.ShouldBe("post.slug_taken");
        error.Kind.ShouldBe(ErrorKind.Conflict);
        error.Fields.ShouldNotBeNull()["slug"].ShouldBe(["taken"]);
    }

    [Fact]
    public async Task Create_Translation_JoinsTheGroupOncePerLanguage()
    {
        var persian = (await CreateAsync(NewCommand(Language.Fa))).ShouldSucceed();
        var translation = NewCommand(Language.En) with { Slug = persian.Slug, TranslationGroup = persian.TranslationGroup };

        var english = (await CreateAsync(translation)).ShouldSucceed();
        var error = (await CreateAsync(translation with { Slug = UniqueSlug() })).ShouldFail();

        english.TranslationGroup.ShouldBe(persian.TranslationGroup);
        error.Code.ShouldBe("post.translation_exists");
    }

    [Fact]
    public async Task Create_UnknownTranslationGroup_ReturnsTranslationGroupNotFound()
    {
        var error = (await CreateAsync(NewCommand(Language.Fa) with { TranslationGroup = Guid.CreateVersion7() })).ShouldFail();

        error.Code.ShouldBe("post.translation_group_not_found");
    }

    [Fact]
    public async Task Create_CoverThatIsNotAnUploadedImage_ReturnsCoverNotFound()
    {
        var error = (await CreateAsync(NewCommand(Language.En) with { CoverImageId = Guid.CreateVersion7() })).ShouldFail();

        error.Code.ShouldBe("post.cover_not_found");
    }

    [Fact]
    public async Task Create_InvalidFields_ReturnsACodePerField()
    {
        var command = NewCommand(Language.En) with
        {
            Slug = "Not A Slug",
            Title = "   ",
            Excerpt = new string('a', Post.ExcerptMaxLength + 1),
            BodyMarkdown = null!,
            GrowthStage = (GrowthStage)9,
            Tags = [new("کش", "Caching"), new("dotnet", " "), null!],
            SeoTitle = new string('a', Post.SeoTitleMaxLength + 1),
            SeoDescription = new string('a', Post.SeoDescriptionMaxLength + 1),
        };

        var error = (await CreateAsync(command)).ShouldFail();

        error.Code.ShouldBe("post.invalid");
        error.Kind.ShouldBe(ErrorKind.Validation);
        FieldCodes(error).ShouldBe(
        [
            "bodyMarkdown=required",
            "excerpt=too_long",
            "growthStage=invalid_value",
            "seoDescription=too_long",
            "seoTitle=too_long",
            "slug=invalid_slug",
            "tags[0].slug=invalid_slug",
            "tags[1].name=required",
            "tags[2]=required",
            "title=required",
        ]);
    }

    [Fact]
    public async Task Create_TooManyTagsOrOneTwice_IsRefused()
    {
        var tooMany = Enumerable.Range(0, Post.TagsMaxCount + 1).Select(_ => new PostTagDto(UniqueSlug(), "Tag")).ToArray();

        FieldCodes((await CreateAsync(NewCommand(Language.En) with { Tags = tooMany })).ShouldFail()).ShouldBe(["tags=too_many"]);
        FieldCodes((await CreateAsync(NewCommand(Language.En) with { Tags = [new("cache", "Cache"), new("cache", "Caching")] })).ShouldFail())
            .ShouldBe(["tags=invalid_value"]);
    }

    [Fact]
    public async Task Create_TagThatExists_UsesThatTag()
    {
        var tag = new PostTagDto(UniqueSlug(), "Caching");
        (await CreateAsync(NewCommand(Language.En) with { Tags = [tag] })).ShouldSucceed();

        (await CreateAsync(NewCommand(Language.En) with { Tags = [tag] })).ShouldSucceed();

        (await TagsAsync(tag.Slug)).ShouldBe(["En Caching"]);
    }

    [Fact]
    public async Task Update_TagWithAnotherName_RenamesItOnEveryPostOfThatLanguage()
    {
        var tag = new PostTagDto(UniqueSlug(), "Cahcing");
        var command = NewCommand(Language.En) with { Tags = [tag] };
        var edited = (await CreateAsync(command)).ShouldSucceed();
        var other = (await CreateAsync(NewCommand(Language.En) with { Tags = [tag] })).ShouldSucceed();
        (await CreateAsync(NewCommand(Language.Fa) with { Tags = [new(tag.Slug, "کش")] })).ShouldSucceed();

        (await UpdateAsync(edited.Id, ToUpdate(command) with { Tags = [new(tag.Slug, "Caching")] })).ShouldSucceed();

        await using var scope = factory.Services.CreateAsyncScope();
        (await Service(scope).GetAsync(other.Id, Ct)).ShouldSucceed().Tags.ShouldBe([new(tag.Slug, "Caching")]);
        (await TagsAsync(tag.Slug)).ShouldBe(["En Caching", "Fa کش"]);
    }

    [Fact]
    public async Task Update_OtherTags_KeepsAddsAndRemoves()
    {
        PostTagDto kept = new(UniqueSlug(), "A kept"), removed = new(UniqueSlug(), "B removed"), added = new(UniqueSlug(), "C added");
        var command = NewCommand(Language.En) with { Tags = [removed, kept] };
        var post = (await CreateAsync(command)).ShouldSucceed();

        var updated = (await UpdateAsync(post.Id, ToUpdate(command) with { Tags = [added, kept] })).ShouldSucceed();

        updated.Tags.ShouldBe([kept, added]);
        // Off this post, but not gone: other posts may use it.
        (await TagsAsync(removed.Slug)).ShouldBe(["En B removed"]);
    }

    [Fact]
    public async Task Update_PublishedPost_ReplacesFieldsAndKeepsStatusAndDate()
    {
        var created = (await CreateAsync(NewCommand(Language.En) with { SeoTitle = "Old" })).ShouldSucceed();
        var published = (await ChangeStatusAsync(created.Id, PostStatus.Published)).ShouldSucceed();
        var command = ToUpdate(NewCommand(Language.En)) with
        {
            Title = "Caching, rewritten",
            Excerpt = "Why caches still lie.",
            BodyMarkdown = "**New** text",
            GrowthStage = GrowthStage.Evergreen,
        };

        var updated = (await UpdateAsync(created.Id, command)).ShouldSucceed();

        updated.Language.ShouldBe(Language.En);
        updated.TranslationGroup.ShouldBe(created.TranslationGroup);
        updated.Slug.ShouldBe(command.Slug);
        updated.Title.ShouldBe("Caching, rewritten");
        updated.Excerpt.ShouldBe("Why caches still lie.");
        updated.BodyHtml.ShouldBe("<p dir=\"auto\"><strong>New</strong> text</p>");
        updated.GrowthStage.ShouldBe(GrowthStage.Evergreen);
        updated.SeoTitle.ShouldBeNull();
        updated.Status.ShouldBe(PostStatus.Published);
        updated.PublishedAt.ShouldBe(published.PublishedAt);
        updated.CreatedAt.ShouldBe(created.CreatedAt);
    }

    [Theory]
    [InlineData(PostStatus.Published)]
    [InlineData(PostStatus.Archived)]
    public async Task Update_TakingTheTextFromAPostThatWasPublic_IsRefusedWithTheOtherErrors(PostStatus status)
    {
        var post = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();
        (await ChangeStatusAsync(post.Id, PostStatus.Published)).ShouldSucceed();
        (await ChangeStatusAsync(post.Id, status)).ShouldSucceed();

        var error = (await UpdateAsync(post.Id, ToUpdate(NewCommand(Language.En)) with { Title = "", Excerpt = " ", BodyMarkdown = "" })).ShouldFail();

        error.Code.ShouldBe("post.invalid");
        FieldCodes(error).ShouldBe(["bodyMarkdown=required", "excerpt=required", "title=required"]);
    }

    [Fact]
    public async Task Update_SlugOfAnotherPost_ReturnsSlugTakenButItsOwnIsFine()
    {
        var other = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();
        var command = NewCommand(Language.En);
        var post = (await CreateAsync(command)).ShouldSucceed();

        (await UpdateAsync(post.Id, ToUpdate(command) with { Slug = other.Slug })).ShouldFail().Code.ShouldBe("post.slug_taken");
        (await UpdateAsync(post.Id, ToUpdate(command))).ShouldSucceed();
    }

    [Fact]
    public async Task UpdateChangeStatusDelete_UnknownPost_ReturnNotFound()
    {
        var id = Guid.CreateVersion7();
        await using var scope = factory.Services.CreateAsyncScope();

        (await UpdateAsync(id, ToUpdate(NewCommand(Language.En)) with { Slug = "" })).ShouldFail().Code.ShouldBe("post.not_found");
        (await ChangeStatusAsync(id, PostStatus.Published)).ShouldFail().Code.ShouldBe("post.not_found");
        (await Service(scope).DeleteAsync(id, Ct)).Error.Code.ShouldBe("post.not_found");
    }

    [Fact]
    public async Task ChangeStatus_PublishedTakenBackAndPublishedAgain_KeepsTheFirstDate()
    {
        var post = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();
        var before = DateTimeOffset.UtcNow;

        var first = (await ChangeStatusAsync(post.Id, PostStatus.Published)).ShouldSucceed();
        var draft = (await ChangeStatusAsync(post.Id, PostStatus.Draft)).ShouldSucceed();
        var again = (await ChangeStatusAsync(post.Id, PostStatus.Published)).ShouldSucceed();

        first.Status.ShouldBe(PostStatus.Published);
        // PostgreSQL keeps microseconds, .NET counts ten times finer: allow for the cut-off digit.
        first.PublishedAt.ShouldNotBeNull().ShouldBeInRange(before.AddMilliseconds(-1), DateTimeOffset.UtcNow);
        draft.Status.ShouldBe(PostStatus.Draft);
        draft.PublishedAt.ShouldBe(first.PublishedAt);
        again.Status.ShouldBe(PostStatus.Published);
        again.PublishedAt.ShouldBe(first.PublishedAt);
    }

    [Fact]
    public async Task ChangeStatus_PublishingAnUnfinishedDraft_NamesWhatIsMissing()
    {
        var post = (await CreateAsync(NewCommand(Language.En) with { Excerpt = "" })).ShouldSucceed();

        var error = (await ChangeStatusAsync(post.Id, PostStatus.Published)).ShouldFail();

        error.Code.ShouldBe("post.incomplete");
        error.Kind.ShouldBe(ErrorKind.Conflict);
        FieldCodes(error).ShouldBe(["excerpt=required"]);
    }

    [Fact]
    public async Task ChangeStatus_ArchivingADraft_IsRefused()
    {
        var post = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();

        (await ChangeStatusAsync(post.Id, PostStatus.Archived)).ShouldFail().Code.ShouldBe("post.draft_not_archivable");
    }

    [Fact]
    public async Task Delete_ExistingPost_KeepsItsTranslationAndTags()
    {
        var tag = new PostTagDto(UniqueSlug(), "Caching");
        var english = (await CreateAsync(NewCommand(Language.En) with { Tags = [tag] })).ShouldSucceed();
        var persian = (await CreateAsync(NewCommand(Language.Fa) with { TranslationGroup = english.TranslationGroup })).ShouldSucceed();

        await using var scope = factory.Services.CreateAsyncScope();
        var service = Service(scope);
        (await service.DeleteAsync(english.Id, Ct)).IsSuccess.ShouldBeTrue();

        (await service.GetAsync(english.Id, Ct)).ShouldFail().Code.ShouldBe("post.not_found");
        (await service.GetAsync(persian.Id, Ct)).ShouldSucceed();
        (await TagsAsync(tag.Slug)).ShouldBe(["En Caching"]);
    }

    [Fact]
    public async Task List_Filters_NarrowByTitleLanguageAndStatus()
    {
        var word = $"Word{Guid.NewGuid():N}";
        var draft = (await CreateAsync(NewCommand(Language.En) with { Title = $"Draft {word}" })).ShouldSucceed();
        var published = (await CreateAsync(NewCommand(Language.En) with { Title = $"Public {word} 100%" })).ShouldSucceed();
        var persian = (await CreateAsync(NewCommand(Language.Fa) with { Title = $"فارسی {word}" })).ShouldSucceed();
        (await ChangeStatusAsync(published.Id, PostStatus.Published)).ShouldSucceed();

        // The one changed last is first: publishing was the last change.
        (await ListIdsAsync(new(Search: $" {word.ToUpperInvariant()} "))).ShouldBe([published.Id, persian.Id, draft.Id]);
        (await ListIdsAsync(new(Language.En, Search: word))).ShouldBe([published.Id, draft.Id]);
        (await ListIdsAsync(new(Language.En, PostStatus.Draft, word))).ShouldBe([draft.Id]);
        // In SQL's LIKE a % is any text; here it is a character of the title.
        (await ListIdsAsync(new(Search: $"{word}%"))).ShouldBeEmpty();
        (await ListIdsAsync(new(Search: $"{word} 100%"))).ShouldBe([published.Id]);
    }

    [Fact]
    public async Task List_SecondPage_ReturnsTheRestAndCountsAll()
    {
        var word = $"word{Guid.NewGuid():N}";
        var oldest = (await CreateAsync(NewCommand(Language.En) with { Title = word })).ShouldSucceed();
        (await CreateAsync(NewCommand(Language.En) with { Title = word })).ShouldSucceed();
        (await CreateAsync(NewCommand(Language.En) with { Title = word })).ShouldSucceed();

        await using var scope = factory.Services.CreateAsyncScope();
        var page = await Service(scope).ListAsync(new(Search: word), PageRequest.Create(page: 2, pageSize: 2), Ct);

        page.Items.Select(item => item.Id).ShouldBe([oldest.Id]);
        page.TotalCount.ShouldBe(3);
        page.TotalPages.ShouldBe(2);
    }

    [Fact]
    public async Task EveryChange_TellsTheFrontend_ARefusedOneDoesNot()
    {
        var command = NewCommand(Language.En);
        var post = (await CreateAsync(command)).ShouldSucceed();
        RevalidationsOf(post.Id).ShouldBe(1);

        (await UpdateAsync(post.Id, ToUpdate(command) with { Title = "" })).ShouldFail();
        (await ChangeStatusAsync(post.Id, PostStatus.Archived)).ShouldFail();
        RevalidationsOf(post.Id).ShouldBe(1);

        (await UpdateAsync(post.Id, ToUpdate(command))).ShouldSucceed();
        (await ChangeStatusAsync(post.Id, PostStatus.Published)).ShouldSucceed();
        RevalidationsOf(post.Id).ShouldBe(3);

        await using var scope = factory.Services.CreateAsyncScope();
        (await Service(scope).DeleteAsync(post.Id, Ct)).IsSuccess.ShouldBeTrue();
        RevalidationsOf(post.Id).ShouldBe(4);
    }

    private static CreatePostCommand NewCommand(Language language) => new(
        Language: language,
        TranslationGroup: null,
        Slug: UniqueSlug(),
        Title: "Caching",
        Excerpt: "Why caches lie.",
        BodyMarkdown: "## Why\n\nText.",
        GrowthStage: GrowthStage.Seedling,
        Tags: [],
        CoverImageId: null,
        SeoTitle: null,
        SeoDescription: null,
        AllowComments: true);

    private static UpdatePostCommand ToUpdate(CreatePostCommand c) => new(
        c.Slug, c.Title, c.Excerpt, c.BodyMarkdown, c.GrowthStage, c.Tags, c.CoverImageId, c.SeoTitle, c.SeoDescription, c.AllowComments);

    private static string UniqueSlug() => $"test-{Guid.NewGuid():N}";

    /// <summary>The marked fields as <c>field=code</c>, sorted.</summary>
    private static IEnumerable<string> FieldCodes(Error error) =>
        error.Fields.ShouldNotBeNull().Select(field => $"{field.Key}={string.Join('|', field.Value)}").Order(StringComparer.Ordinal);

    private static PostAdminService Service(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<PostAdminService>();

    private async Task<Result<PostDetailsDto>> CreateAsync(CreatePostCommand command)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await Service(scope).CreateAsync(command, Ct);
    }

    private async Task<Result<PostDetailsDto>> UpdateAsync(Guid id, UpdatePostCommand command)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await Service(scope).UpdateAsync(id, command, Ct);
    }

    private async Task<Result<PostDetailsDto>> ChangeStatusAsync(Guid id, PostStatus status)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await Service(scope).ChangeStatusAsync(id, new(status), Ct);
    }

    private async Task<IEnumerable<Guid>> ListIdsAsync(PostListFilter filter)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return (await Service(scope).ListAsync(filter, PageRequest.Create(null, null), Ct)).Items.Select(item => item.Id);
    }

    /// <summary>The tags with this slug as <c>language name</c>, sorted.</summary>
    private async Task<IEnumerable<string>> TagsAsync(string slug)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var wanted = Slug.Create(slug);
        var tags = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Tags.AsNoTracking().Where(tag => tag.Slug == wanted).ToListAsync(Ct);
        return tags.Select(tag => $"{tag.Language} {tag.Name}").Order(StringComparer.Ordinal);
    }

    private int RevalidationsOf(Guid id) => factory.Frontend.Calls.Count(call => call.Tags.SequenceEqual(["blog", $"post:{id}"]));

    private async Task<MediaFile> SaveImageAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var file = MediaFile.Create($"test/{Guid.NewGuid():N}.png", "cover.png", "image/png", 100, 1200, 630);
        db.MediaFiles.Add(file);
        await db.SaveChangesAsync(Ct);
        return file;
    }
}
