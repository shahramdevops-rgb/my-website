using PersonalSite.Domain.Blog;
using PersonalSite.Domain.Common;

namespace PersonalSite.UnitTests.Blog;

public sealed class PostTests
{
    private static readonly DateTimeOffset _monday = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _friday = _monday.AddDays(4);

    [Fact]
    public void Create_NewPost_StartsAsSeedlingDraftWithOwnTranslationGroup()
    {
        var post = Post.Create(Language.Fa, Slug.Create("caching"), "  Caching  ");

        post.Status.ShouldBe(PostStatus.Draft);
        post.GrowthStage.ShouldBe(GrowthStage.Seedling);
        post.PublishedAt.ShouldBeNull();
        post.Title.ShouldBe("Caching");
        post.Excerpt.ShouldBeEmpty();
        post.TranslationGroup.ShouldNotBe(Guid.Empty);
        post.AllowComments.ShouldBeTrue();
        post.Tags.ShouldBeEmpty();
        post.IsComplete.ShouldBeFalse();
    }

    [Fact]
    public void Create_WithTranslationGroup_JoinsThatGroup()
    {
        var persian = NewDraft();

        var english = Post.Create(Language.En, persian.Slug, "Caching", translationGroup: persian.TranslationGroup);

        english.TranslationGroup.ShouldBe(persian.TranslationGroup);
    }

    [Fact]
    public void Create_EmptyTranslationGroup_Throws()
    {
        Should.Throw<ArgumentException>(() => Post.Create(Language.Fa, Slug.Create("caching"), "Caching", translationGroup: Guid.Empty));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankTitle_Throws(string title)
    {
        Should.Throw<ArgumentException>(() => Post.Create(Language.Fa, Slug.Create("caching"), title));
    }

    [Fact]
    public void UpdateDetails_ExcerptTooLong_ThrowsAndChangesNothing()
    {
        var post = NewDraft();

        Should.Throw<ArgumentException>(() => post.UpdateDetails("New title", new string('a', Post.ExcerptMaxLength + 1)));

        post.Title.ShouldBe("Caching");
    }

    [Fact]
    public void Publish_CompleteDraft_IsPublicSinceNow()
    {
        var post = NewDraft();

        post.Publish(_monday);

        post.Status.ShouldBe(PostStatus.Published);
        post.PublishedAt.ShouldBe(_monday);
    }

    [Fact]
    public void Publish_Twice_KeepsTheFirstDate()
    {
        var post = NewPublished();

        post.Publish(_friday);

        post.PublishedAt.ShouldBe(_monday);
    }

    [Fact]
    public void Publish_AfterUnpublish_KeepsTheFirstDate()
    {
        var post = NewPublished();
        post.Unpublish();

        post.Publish(_friday);

        post.Status.ShouldBe(PostStatus.Published);
        post.PublishedAt.ShouldBe(_monday);
    }

    [Fact]
    public void Publish_ArchivedPost_IsPublicAgain()
    {
        var post = NewPublished();
        post.Archive();

        post.Publish(_friday);

        post.Status.ShouldBe(PostStatus.Published);
    }

    [Theory]
    [InlineData(null, "Text.")]
    [InlineData("Why caches lie.", "")]
    [InlineData("Why caches lie.", "  \n ")]
    public void Publish_WithoutExcerptOrText_ThrowsAndStaysDraft(string? excerpt, string markdown)
    {
        var post = Post.Create(Language.Fa, Slug.Create("caching"), "Caching", excerpt);
        post.SetBody(markdown, "", 0);

        Should.Throw<InvalidOperationException>(() => post.Publish(_monday));

        post.Status.ShouldBe(PostStatus.Draft);
        post.PublishedAt.ShouldBeNull();
    }

    [Fact]
    public void Unpublish_PublishedPost_IsDraftAgain()
    {
        var post = NewPublished();

        post.Unpublish();

        post.Status.ShouldBe(PostStatus.Draft);
    }

    [Fact]
    public void Archive_PublishedPost_IsArchived()
    {
        var post = NewPublished();

        post.Archive();

        post.Status.ShouldBe(PostStatus.Archived);
        post.PublishedAt.ShouldBe(_monday);
    }

    [Fact]
    public void Archive_Draft_Throws()
    {
        var post = NewDraft();

        Should.Throw<InvalidOperationException>(post.Archive);
    }

    // Otherwise a post could be public and then lose what Publish() asked for.
    [Fact]
    public void Edit_PublishedPost_CannotLoseExcerptOrText()
    {
        var post = NewPublished();

        Should.Throw<ArgumentException>(() => post.UpdateDetails("New title", " "));
        Should.Throw<ArgumentException>(() => post.SetBody("", "", 0));

        post.Title.ShouldBe("Caching");
        post.BodyMarkdown.ShouldBe("Text.");
    }

    [Fact]
    public void SetBody_Draft_StoresOneRendering()
    {
        var post = NewDraft();

        post.SetBody("## Why", "<h2 id=\"why\">Why</h2>", 3);

        post.BodyMarkdown.ShouldBe("## Why");
        post.BodyHtml.ShouldBe("<h2 id=\"why\">Why</h2>");
        post.ReadingMinutes.ShouldBe(3);
    }

    [Theory]
    [InlineData(GrowthStage.Budding, GrowthStage.Evergreen)]
    [InlineData(GrowthStage.Evergreen, GrowthStage.Budding)]
    public void SetGrowthStage_AnyDirection_Changes(GrowthStage from, GrowthStage to)
    {
        var post = NewDraft();
        post.SetGrowthStage(from);

        post.SetGrowthStage(to);

        post.GrowthStage.ShouldBe(to);
    }

    [Fact]
    public void SetSeo_BlankValues_AreNoValues()
    {
        var post = NewDraft();
        post.SetSeo("Caching in .NET", "How it works.");

        post.SetSeo(" ", null);

        post.SeoTitle.ShouldBeNull();
        post.SeoDescription.ShouldBeNull();
    }

    [Fact]
    public void SetCoverImage_EmptyGuid_Throws()
    {
        var post = NewDraft();

        Should.Throw<ArgumentException>(() => post.SetCoverImage(Guid.Empty));
    }

    [Fact]
    public void SetTags_NewSet_ReplacesTheOldOne()
    {
        var post = NewDraft();
        var (dotnet, react) = (NewTag("dotnet"), NewTag("react"));
        post.SetTags([dotnet]);

        post.SetTags([react]);

        post.Tags.ShouldBe([react]);
    }

    [Fact]
    public void SetTags_SameTopicTwice_KeepsTheFirst()
    {
        var post = NewDraft();
        var first = NewTag("dotnet");

        post.SetTags([first, NewTag("dotnet")]);

        post.Tags.ShouldBe([first]);
    }

    [Fact]
    public void SetTags_TagOfTheOtherLanguage_ThrowsAndKeepsTheTags()
    {
        var post = NewDraft();
        var own = NewTag("dotnet");
        post.SetTags([own]);

        Should.Throw<ArgumentException>(() => post.SetTags([Tag.Create(Language.En, Slug.Create("react"), "React")]));

        post.Tags.ShouldBe([own]);
    }

    [Fact]
    public void SetTags_TooMany_Throws()
    {
        var post = NewDraft();
        var tags = Enumerable.Range(1, Post.TagsMaxCount + 1).Select(i => NewTag($"tag-{i}"));

        Should.Throw<ArgumentException>(() => post.SetTags(tags));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void CreateTag_BlankName_Throws(string name)
    {
        Should.Throw<ArgumentException>(() => Tag.Create(Language.Fa, Slug.Create("dotnet"), name));
    }

    [Fact]
    public void RenameTag_NewName_IsTrimmedAndKeepsTheSlug()
    {
        var tag = NewTag("dotnet");

        tag.Rename("  .NET ");

        tag.Name.ShouldBe(".NET");
        tag.Slug.ShouldBe(Slug.Create("dotnet"));
        Should.Throw<ArgumentException>(() => tag.Rename(" "));
    }

    private static Post NewDraft()
    {
        var post = Post.Create(Language.Fa, Slug.Create("caching"), "Caching", "Why caches lie.");
        post.SetBody("Text.", "<p>Text.</p>", 1);
        return post;
    }

    private static Post NewPublished()
    {
        var post = NewDraft();
        post.Publish(_monday);
        return post;
    }

    private static Tag NewTag(string slug) => Tag.Create(Language.Fa, Slug.Create(slug), slug);
}
