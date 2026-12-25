using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Common.Embeddings;
using PersonalSite.Application.Projects;
using PersonalSite.Application.Search;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Search;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.IntegrationTests.Infrastructure;
using PersonalSite.IntegrationTests.Projects;

namespace PersonalSite.IntegrationTests.Search;

/// <summary>
/// The whole way in the running app (P12-T2): the admin saves a project, the background worker embeds it with the real
/// model, and a question in other words finds it.
/// </summary>
[Collection(AdminAccountTests.Name)]
public sealed class ContentIndexTests(WebAppFactory factory)
{
    private const string _path = Routes.Api + Routes.Admin + Routes.ContentIndex;

    // The worker does one job after the other, and every project other tests save at the same time is one.
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(60);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_Project_IsFoundByAQuestionInOtherWords()
    {
        var command = ProjectAdminServiceTests.NewCommand(Language.En) with
        {
            Title = "Beehive monitor",
            Summary = "Sensors that watch the temperature and weight of beehives.",
            BodyMarkdown = "## Swarming\n\nA sudden drop in weight means that the colony has left its hive.\n\n## Batteries\n\nOne charge lasts a whole winter.",
        };

        var project = await SaveAsync(service => service.CreateAsync(command, Ct));

        var chunks = await WaitForChunksAsync(project.Id, found => found.Count == 3);
        chunks.Select(chunk => (chunk.Heading, chunk.Path)).ShouldBe(
        [
            (null, $"/projects/{command.Slug}"),
            ("Swarming", $"/projects/{command.Slug}#swarming"),
            ("Batteries", $"/projects/{command.Slug}#batteries"),
        ]);
        chunks[0].Text.ShouldBe("Sensors that watch the temperature and weight of beehives.\n.NET");
        var best = await FindAsync("How do you notice that the bees flew away?", Language.En);
        best.Title.ShouldBe("Beehive monitor");
        best.Heading.ShouldBe("Swarming");
    }

    [Fact]
    public async Task UpdateAndDelete_Project_ChangeAndRemoveItsChunks()
    {
        var command = ProjectAdminServiceTests.NewCommand(Language.Fa) with { BodyMarkdown = "## مشکل\n\nکمدها دستی داده می‌شدند." };
        var project = await SaveAsync(service => service.CreateAsync(command, Ct));
        await WaitForChunksAsync(project.Id, found => found.Count == 2);

        var changed = ProjectAdminServiceTests.ToUpdate(command) with { Slug = command.Slug + "-new", BodyMarkdown = "یک متن تازه." };
        await SaveAsync(service => service.UpdateAsync(project.Id, changed, Ct));

        var chunks = await WaitForChunksAsync(project.Id, found => found.Any(chunk => chunk.Text == "یک متن تازه."));
        chunks.Count.ShouldBe(2);
        chunks.ShouldAllBe(chunk => chunk.Path == $"/projects/{changed.Slug}" && chunk.Language == Language.Fa);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            (await scope.ServiceProvider.GetRequiredService<ProjectAdminService>().DeleteAsync(project.Id, Ct)).IsSuccess.ShouldBeTrue();
        }

        await WaitForChunksAsync(project.Id, found => found.Count == 0);
    }

    [Fact]
    public async Task Rebuild_ViaApi_IndexesThePagesInBothLanguages()
    {
        await using var admin = await TestUser.CreateAsync(factory, isAdmin: true);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", await admin.SignInAsync());
        client.DefaultRequestHeaders.Add("Sec-Fetch-Site", "same-origin");

        using var response = await client.PostAsync(new Uri($"{_path}{Routes.Rebuild}", UriKind.Relative), content: null, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);

        var status = await PollAsync(
            () => client.GetFromJsonAsync<JsonElement>(new Uri(_path, UriKind.Relative), Ct),
            found => !found.GetProperty("isBusy").GetBoolean());
        status.GetProperty("isEnabled").GetBoolean().ShouldBeTrue();
        status.GetProperty("lastRunFailed").GetBoolean().ShouldBeFalse();
        status.GetProperty("model").GetString().ShouldBe("multilingual-e5-small");
        // Six pages in two languages, and whatever projects other tests have at the moment.
        status.GetProperty("documents").GetInt32().ShouldBeGreaterThanOrEqualTo(12);
        status.GetProperty("chunks").GetInt32().ShouldBeGreaterThan(80);
        status.GetProperty("updatedAt").GetDateTimeOffset().ShouldBeGreaterThan(DateTimeOffset.UtcNow.AddMinutes(-5));

        (await FindAsync("آیا فارغ‌التحصیل دانشگاه هستی؟", Language.Fa)).Path.ShouldBeOneOf("/resume", "/about");
    }

    private async Task<ProjectDetailsDto> SaveAsync(
        Func<ProjectAdminService, Task<Application.Common.Results.Result<ProjectDetailsDto>>> save)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var result = await save(scope.ServiceProvider.GetRequiredService<ProjectAdminService>());
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    private async Task<ContentMatch> FindAsync(string question, Language language)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var embeddings = scope.ServiceProvider.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();
        var search = scope.ServiceProvider.GetRequiredService<IContentVectorSearch>();
        return (await search.FindNearestAsync(await embeddings.EmbedQuestionAsync(question, Ct), language, count: 1, Ct)).ShouldHaveSingleItem();
    }

    private Task<List<ContentChunk>> WaitForChunksAsync(Guid projectId, Func<List<ContentChunk>, bool> until) => PollAsync(
        async () =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<AppDbContext>().ContentChunks.AsNoTracking()
                .Where(chunk => chunk.OwnerType == ContentOwnerType.Project && chunk.OwnerKey == projectId.ToString())
                .OrderBy(chunk => chunk.ChunkIndex)
                .ToListAsync(Ct);
        },
        until);

    private static async Task<T> PollAsync<T>(Func<Task<T>> read, Func<T, bool> until)
    {
        var deadline = DateTimeOffset.UtcNow + _patience;
        while (true)
        {
            var value = await read();
            if (until(value))
            {
                return value;
            }

            (DateTimeOffset.UtcNow < deadline).ShouldBeTrue("The background worker did not get there in time.");
            await Task.Delay(100, Ct);
        }
    }
}
