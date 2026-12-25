using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Application.Common.Paging;
using PersonalSite.Application.Projects;
using PersonalSite.Application.Resume;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Media;
using PersonalSite.Domain.Projects;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.IntegrationTests.Infrastructure;
using static PersonalSite.IntegrationTests.Projects.ProjectAdminServiceTests;

namespace PersonalSite.IntegrationTests.Projects;

/// <summary><c>/api/projects</c>, what visitors read (P6-T7): one language, the admin's order, nothing internal.</summary>
public sealed class PublicProjectsTests(WebAppFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_OneLanguage_ReturnsItsProjectsInAdminOrder()
    {
        await using var isolated = await IsolatedProjects.BeginAsync(factory, Ct);
        var first = (await isolated.Service.CreateAsync(NewCommand(Language.Fa), Ct)).ShouldSucceed();
        var second = (await isolated.Service.CreateAsync(NewCommand(Language.Fa), Ct)).ShouldSucceed();
        (await isolated.Service.CreateAsync(NewCommand(Language.En), Ct)).ShouldSucceed();
        (await isolated.Service.ReorderAsync(new(Language.Fa, [second.Id, first.Id]), Ct)).IsSuccess.ShouldBeTrue();

        var list = await isolated.PublicService.ListAsync(Language.Fa, PageRequest.Create(null, null), Ct);
        var secondPage = await isolated.PublicService.ListAsync(Language.Fa, PageRequest.Create(2, 1), Ct);

        list.Items.Select(project => project.Slug).ShouldBe([second.Slug, first.Slug]);
        list.TotalCount.ShouldBe(2);
        secondPage.Items.ShouldHaveSingleItem().Slug.ShouldBe(first.Slug);
    }

    [Fact]
    public async Task List_TechStack_HasResumeNamesInTheAdminsOrder()
    {
        await using var isolated = await IsolatedProjects.BeginAsync(factory, Ct);
        (await isolated.Service.CreateAsync(NewCommand(Language.En) with { TechStack = ["postgresql", "csharp"] }, Ct)).ShouldSucceed();

        var project = (await isolated.PublicService.ListAsync(Language.En, PageRequest.Create(null, null), Ct)).Items.ShouldHaveSingleItem();

        project.TechStack.ShouldBe([
            new ProjectTechDto("postgresql", "PostgreSQL", TechCategory.Database),
            new ProjectTechDto("csharp", "C#", TechCategory.Backend),
        ]);
    }

    [Fact]
    public async Task Get_ProjectWithCoverAndTranslation_ReturnsTheWholeCaseStudy()
    {
        var cover = await SaveImageAsync("A map of lockers");
        await using var scope = factory.Services.CreateAsyncScope();
        var admin = scope.ServiceProvider.GetRequiredService<ProjectAdminService>();
        var original = (await admin.CreateAsync(
            NewCommand(Language.En) with
            {
                BodyMarkdown = "## Problem\n\nText.\n\n### Detail\n\n## Key decisions",
                LiveUrl = "https://example.com",
                CoverImageId = cover.Id,
                StartedOn = new DateOnly(2026, 9, 1),
            },
            Ct)).ShouldSucceed();
        var persian = (await admin.CreateAsync(
            NewCommand(Language.Fa) with { TranslationGroup = original.TranslationGroup }, Ct)).ShouldSucceed();

        var project = (await scope.ServiceProvider.GetRequiredService<ProjectService>().GetAsync(Language.En, original.Slug, Ct)).ShouldSucceed();

        project.LiveUrl.ShouldBe("https://example.com");
        project.StartedOn.ShouldBe(new DateOnly(2026, 9, 1));
        project.Cover.ShouldBe(new ProjectCoverDto($"/media/{cover.StorageKey}", 1200, 630, "A map of lockers"));
        project.Translations.ShouldBe([new ProjectTranslationDto(Language.Fa, persian.Slug)]);
        project.TableOfContents.Select(entry => (entry.Level, entry.Text)).ShouldBe([(2, "Problem"), (3, "Detail"), (2, "Key decisions")]);
        // Every entry links to a heading that is really in the stored HTML.
        project.TableOfContents.ShouldAllBe(entry => project.BodyHtml.Contains($"id=\"{entry.Id}\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_WrongLanguageUnknownOrMalformedSlug_IsNotFound()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var command = NewCommand(Language.En);
        (await scope.ServiceProvider.GetRequiredService<ProjectAdminService>().CreateAsync(command, Ct)).ShouldSucceed();
        var service = scope.ServiceProvider.GetRequiredService<ProjectService>();

        foreach (var (language, slug) in new[] { (Language.Fa, command.Slug), (Language.En, "no-such-project"), (Language.En, "Not A Slug!") })
        {
            (await service.GetAsync(language, slug, Ct)).ShouldFail().Code.ShouldBe("project.not_found");
        }
    }

    [Fact]
    public async Task Endpoints_Anonymous_ShowNothingInternal()
    {
        var command = NewCommand(Language.En) with { HealthUrl = "https://internal.example.com/health", DemoKey = DemoKey.Cinema };
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            (await scope.ServiceProvider.GetRequiredService<ProjectAdminService>().CreateAsync(command, Ct)).ShouldSucceed();
        }

        using var client = factory.CreateClient();
        var list = await client.GetStringAsync(new Uri("/api/projects?lang=en&pageSize=100", UriKind.Relative), Ct);
        var details = await client.GetStringAsync(new Uri($"/api/projects/en/{command.Slug}", UriKind.Relative), Ct);

        foreach (var body in new[] { list, details })
        {
            body.ShouldContain(command.Slug);
            body.ShouldNotContain("internal.example.com");
            body.ShouldNotContain("bodyMarkdown");
        }

        var project = JsonDocument.Parse(details).RootElement;
        project.GetProperty("status").GetString().ShouldBe("inProgress");
        // The front-end decides by this name whether the page gets a live demo (P6-T11).
        project.GetProperty("demoKey").GetString().ShouldBe("cinema");
        JsonDocument.Parse(list).RootElement.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("slug").GetString() == command.Slug)
            .GetProperty("demoKey").GetString().ShouldBe("cinema");
    }

    [Theory]
    [InlineData("/api/projects", HttpStatusCode.BadRequest)]
    [InlineData("/api/projects?lang=de", HttpStatusCode.BadRequest)]
    [InlineData("/api/projects/de/some-project", HttpStatusCode.BadRequest)]
    [InlineData("/api/projects/en/no-such-project", HttpStatusCode.NotFound)]
    public async Task Endpoints_BadLanguageOrUnknownSlug_AnswerProblemDetails(string url, HttpStatusCode expected)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(url, UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(expected);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetInt32().ShouldBe((int)expected);
    }

    private async Task<MediaFile> SaveImageAsync(string altText)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var file = MediaFile.Create($"test/{Guid.NewGuid():N}.png", "cover.png", "image/png", 100, 1200, 630, altText);
        db.MediaFiles.Add(file);
        await db.SaveChangesAsync(Ct);
        return file;
    }
}
