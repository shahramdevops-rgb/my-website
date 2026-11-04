using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Application.Common.Paging;
using PersonalSite.Application.Common.Results;
using PersonalSite.Application.Projects;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Media;
using PersonalSite.Domain.Projects;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Projects;

/// <summary>
/// The project admin use cases (P6-T4) on real PostgreSQL. Each test makes its own slugs, so tests running at the
/// same time on the shared database never collide.
/// </summary>
public sealed class ProjectAdminServiceTests(WebAppFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_ValidCommand_SavesProjectWithRenderedSafeBody()
    {
        var cover = await SaveImageAsync();
        var command = NewCommand(Language.En) with
        {
            BodyMarkdown = "## Problem\n\nToo many check-ins. <script>alert(1)</script>",
            Status = ProjectStatus.Live,
            IsFeatured = true,
            LiveUrl = "https://gym.example.com",
            HealthUrl = "https://gym.example.com/health",
            DemoKey = DemoKey.Gym,
            TechStack = ["postgresql", "dotnet"],
            CoverImageId = cover.Id,
            StartedOn = new DateOnly(2024, 3, 1),
        };

        var project = (await CreateAsync(command)).ShouldSucceed();

        project.Slug.ShouldBe(command.Slug);
        project.BodyMarkdown.ShouldBe(command.BodyMarkdown);
        project.BodyHtml.ShouldContain("<h2 id=\"problem\" dir=\"auto\">Problem</h2>");
        project.BodyHtml.ShouldNotContain("<script");
        project.Status.ShouldBe(ProjectStatus.Live);
        project.IsFeatured.ShouldBeTrue();
        project.LiveUrl.ShouldBe("https://gym.example.com");
        project.DemoKey.ShouldBe(DemoKey.Gym);
        project.TechStack.ShouldBe(["postgresql", "dotnet"]);
        project.CoverImageUrl.ShouldBe("/media/" + cover.StorageKey);
        project.StartedOn.ShouldBe(new DateOnly(2024, 3, 1));
        project.FinishedOn.ShouldBeNull();
        // Deep comparison: the record's TechStack is a list, which a record's own Equals compares by reference.
        await using var scope = factory.Services.CreateAsyncScope();
        (await Service(scope).GetAsync(project.Id, Ct)).ShouldSucceed().ShouldBeEquivalentTo(project);
    }

    [Fact]
    public async Task Create_SameSlugInSameLanguage_ReturnsSlugTaken()
    {
        var first = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();

        var error = (await CreateAsync(NewCommand(Language.En) with { Slug = first.Slug })).ShouldFail();

        error.Code.ShouldBe("project.slug_taken");
        error.Kind.ShouldBe(ErrorKind.Conflict);
        error.Fields.ShouldNotBeNull()["slug"].ShouldBe(["taken"]);
    }

    [Fact]
    public async Task Create_TranslationWithSameSlug_JoinsTheGroup()
    {
        var english = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();

        var persian = (await CreateAsync(NewCommand(Language.Fa) with { Slug = english.Slug, TranslationGroup = english.TranslationGroup })).ShouldSucceed();

        persian.TranslationGroup.ShouldBe(english.TranslationGroup);
        persian.Language.ShouldBe(Language.Fa);
    }

    [Fact]
    public async Task Create_SecondTranslationInSameLanguage_ReturnsTranslationExists()
    {
        var english = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();

        var error = (await CreateAsync(NewCommand(Language.En) with { TranslationGroup = english.TranslationGroup })).ShouldFail();

        error.Code.ShouldBe("project.translation_exists");
        error.Kind.ShouldBe(ErrorKind.Conflict);
    }

    [Fact]
    public async Task Create_UnknownTranslationGroup_ReturnsTranslationGroupNotFound()
    {
        var error = (await CreateAsync(NewCommand(Language.Fa) with { TranslationGroup = Guid.CreateVersion7() })).ShouldFail();

        error.Code.ShouldBe("project.translation_group_not_found");
        error.Fields.ShouldNotBeNull()["translationGroup"].ShouldBe(["not_found"]);
    }

    [Fact]
    public async Task Create_InvalidFields_ReturnsACodePerFieldAndSavesNothing()
    {
        var command = NewCommand(Language.En) with
        {
            Slug = "Not A Slug",
            Title = "   ",
            LiveUrl = "javascript:alert(1)",
            HealthUrl = "http://gym.example.com/health",
            TechStack = ["dotnet", "cobol"],
            Status = ProjectStatus.Archived,
            IsFeatured = true,
            StartedOn = new DateOnly(2025, 1, 1),
            FinishedOn = new DateOnly(2024, 1, 1),
        };

        var error = (await CreateAsync(command)).ShouldFail();

        error.Code.ShouldBe("project.invalid");
        error.Kind.ShouldBe(ErrorKind.Validation);
        error.Fields.ShouldNotBeNull()
            .Select(field => $"{field.Key}={string.Join('|', field.Value)}")
            .Order(StringComparer.Ordinal)
            .ShouldBe(
            [
                "finishedOn=period_reversed",
                "healthUrl=https_required",
                "isFeatured=featured_archived",
                "liveUrl=invalid_url",
                "slug=invalid_slug",
                "techStack[1]=unknown_tech",
                "title=required",
            ]);
    }

    [Fact]
    public async Task Create_CoverThatIsNotAnUploadedImage_ReturnsCoverNotFound()
    {
        var error = (await CreateAsync(NewCommand(Language.En) with { CoverImageId = Guid.CreateVersion7() })).ShouldFail();

        error.Code.ShouldBe("project.cover_not_found");
    }

    [Fact]
    public async Task Create_SecondProjectInALanguage_GoesToTheEndOfItsList()
    {
        var first = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();

        var second = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();

        second.SortOrder.ShouldBeGreaterThan(first.SortOrder);
    }

    [Fact]
    public async Task Update_ExistingProject_ReplacesFieldsAndRendersTheNewBody()
    {
        var created = (await CreateAsync(NewCommand(Language.En) with { IsFeatured = true, LiveUrl = "https://old.example.com" })).ShouldSucceed();
        var newSlug = UniqueSlug();

        await using var scope = factory.Services.CreateAsyncScope();
        var updated = (await Service(scope).UpdateAsync(created.Id, ToUpdate(NewCommand(Language.En)) with
        {
            Slug = newSlug,
            Title = "Gym system, rewritten",
            BodyMarkdown = "**New** body",
            Status = ProjectStatus.Archived,
            IsFeatured = false,
            LiveUrl = "",
        }, Ct)).ShouldSucceed();

        updated.Id.ShouldBe(created.Id);
        updated.Language.ShouldBe(Language.En);
        updated.TranslationGroup.ShouldBe(created.TranslationGroup);
        updated.Slug.ShouldBe(newSlug);
        updated.Title.ShouldBe("Gym system, rewritten");
        updated.BodyHtml.ShouldBe("<p dir=\"auto\"><strong>New</strong> body</p>");
        updated.Status.ShouldBe(ProjectStatus.Archived);
        updated.IsFeatured.ShouldBeFalse();
        updated.LiveUrl.ShouldBeNull();
        updated.SortOrder.ShouldBe(created.SortOrder);
        updated.CreatedAt.ShouldBe(created.CreatedAt);
    }

    [Fact]
    public async Task Update_KeepingItsOwnSlug_Succeeds()
    {
        var created = (await CreateAsync(NewCommand(Language.Fa))).ShouldSucceed();

        await using var scope = factory.Services.CreateAsyncScope();
        var result = await Service(scope).UpdateAsync(created.Id, ToUpdate(NewCommand(Language.Fa)) with { Slug = created.Slug }, Ct);

        result.ShouldSucceed().Slug.ShouldBe(created.Slug);
    }

    [Fact]
    public async Task Update_SlugOfAnotherProject_ReturnsSlugTaken()
    {
        var other = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();
        var project = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();

        await using var scope = factory.Services.CreateAsyncScope();
        var error = (await Service(scope).UpdateAsync(project.Id, ToUpdate(NewCommand(Language.En)) with { Slug = other.Slug }, Ct)).ShouldFail();

        error.Code.ShouldBe("project.slug_taken");
    }

    [Fact]
    public async Task Update_UnknownProject_ReturnsNotFoundEvenWithAnInvalidBody()
    {
        await using var scope = factory.Services.CreateAsyncScope();

        var error = (await Service(scope).UpdateAsync(Guid.CreateVersion7(), ToUpdate(NewCommand(Language.En)) with { Slug = "" }, Ct)).ShouldFail();

        error.Code.ShouldBe("project.not_found");
        error.Kind.ShouldBe(ErrorKind.NotFound);
    }

    [Fact]
    public async Task Delete_ExistingProject_RemovesOnlyThatOne()
    {
        var english = (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();
        var persian = (await CreateAsync(NewCommand(Language.Fa) with { TranslationGroup = english.TranslationGroup })).ShouldSucceed();

        await using var scope = factory.Services.CreateAsyncScope();
        var service = Service(scope);
        (await service.DeleteAsync(english.Id, Ct)).IsSuccess.ShouldBeTrue();

        (await service.GetAsync(english.Id, Ct)).ShouldFail().Code.ShouldBe("project.not_found");
        (await service.GetAsync(persian.Id, Ct)).ShouldSucceed();
        (await service.DeleteAsync(english.Id, Ct)).Error.Code.ShouldBe("project.not_found");
    }

    [Fact]
    public async Task List_PageOfTwo_ReturnsAtMostTwoAndCountsAll()
    {
        (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();
        (await CreateAsync(NewCommand(Language.En))).ShouldSucceed();
        (await CreateAsync(NewCommand(Language.Fa))).ShouldSucceed();

        await using var scope = factory.Services.CreateAsyncScope();
        var page = await Service(scope).ListAsync(PageRequest.Create(page: 1, pageSize: 2), Ct);

        page.Items.Count.ShouldBe(2);
        page.PageSize.ShouldBe(2);
        page.TotalCount.ShouldBeGreaterThanOrEqualTo(3);
        page.TotalPages.ShouldBe((int)Math.Ceiling(page.TotalCount / 2.0));
    }

    internal static CreateProjectCommand NewCommand(Language language) => new(
        Language: language,
        TranslationGroup: null,
        Slug: UniqueSlug(),
        Title: "Gym management system",
        Summary: "Check-ins, lockers and memberships for a real gym.",
        BodyMarkdown: "## Problem\n\nText.",
        Status: ProjectStatus.InProgress,
        IsFeatured: false,
        LiveUrl: null,
        SourceUrl: null,
        HealthUrl: null,
        DemoKey: null,
        TechStack: ["dotnet"],
        CoverImageId: null,
        StartedOn: null,
        FinishedOn: null);

    private static UpdateProjectCommand ToUpdate(CreateProjectCommand c) => new(
        c.Slug, c.Title, c.Summary, c.BodyMarkdown, c.Status, c.IsFeatured, c.LiveUrl, c.SourceUrl, c.HealthUrl,
        c.DemoKey, c.TechStack, c.CoverImageId, c.StartedOn, c.FinishedOn);

    private static string UniqueSlug() => $"test-{Guid.NewGuid():N}";

    private static ProjectAdminService Service(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<ProjectAdminService>();

    private async Task<Result<ProjectDetailsDto>> CreateAsync(CreateProjectCommand command)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await Service(scope).CreateAsync(command, Ct);
    }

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

internal static class ResultAssertions
{
    public static T ShouldSucceed<T>(this Result<T> result)
    {
        result.IsSuccess.ShouldBeTrue(result.IsSuccess ? null : $"{result.Error.Code}: {string.Join(", ", result.Error.Fields?.Select(f => $"{f.Key}={string.Join('|', f.Value)}") ?? [])}");
        return result.Value;
    }

    public static Error ShouldFail<T>(this Result<T> result)
    {
        result.IsSuccess.ShouldBeFalse();
        return result.Error;
    }
}
