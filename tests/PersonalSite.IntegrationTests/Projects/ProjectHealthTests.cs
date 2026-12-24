using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Application.Projects;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Projects;
using PersonalSite.Infrastructure.Monitoring;
using PersonalSite.IntegrationTests.Infrastructure;
using static PersonalSite.IntegrationTests.Projects.ProjectAdminServiceTests;

namespace PersonalSite.IntegrationTests.Projects;

/// <summary>
/// <c>/api/projects/health</c> and which projects are watched (P6-T8). The monitor is off in this host (WebAppFactory);
/// what its checks mean is tested in the unit tests.
/// </summary>
public sealed class ProjectHealthTests(WebAppFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ListUrls_SharedArchivedAndUnwatched_GivesEachWatchedUrlOnce()
    {
        await using var isolated = await IsolatedProjects.BeginAsync(factory, Ct);
        (await isolated.Service.CreateAsync(NewCommand(Language.En) with { HealthUrl = "https://b.example.com/health" }, Ct)).ShouldSucceed();
        (await isolated.Service.CreateAsync(NewCommand(Language.Fa) with { HealthUrl = "https://b.example.com/health" }, Ct)).ShouldSucceed();
        (await isolated.Service.CreateAsync(NewCommand(Language.En) with { HealthUrl = "https://a.example.com/health" }, Ct)).ShouldSucceed();
        (await isolated.Service.CreateAsync(NewCommand(Language.En) with { HealthUrl = "https://old.example.com/health", Status = ProjectStatus.Archived }, Ct)).ShouldSucceed();
        (await isolated.Service.CreateAsync(NewCommand(Language.En), Ct)).ShouldSucceed();

        var urls = await isolated.HealthService.ListUrlsAsync(Ct);

        urls.Select(url => url.OriginalString).ShouldBe(["https://a.example.com/health", "https://b.example.com/health"]);
    }

    [Fact]
    public async Task List_WatchedProjects_HaveTheLastCheckOrUnknown()
    {
        await using var isolated = await IsolatedProjects.BeginAsync(factory, Ct);
        var (upUrl, newUrl) = ($"https://{Guid.NewGuid():N}.example.com/health", $"https://{Guid.NewGuid():N}.example.com/health");
        var up = (await isolated.Service.CreateAsync(NewCommand(Language.En) with { HealthUrl = upUrl }, Ct)).ShouldSucceed();
        var notChecked = (await isolated.Service.CreateAsync(NewCommand(Language.En) with { HealthUrl = newUrl }, Ct)).ShouldSucceed();
        (await isolated.Service.CreateAsync(NewCommand(Language.En), Ct)).ShouldSucceed();
        (await isolated.Service.CreateAsync(NewCommand(Language.Fa) with { HealthUrl = upUrl }, Ct)).ShouldSucceed();
        var checkedAt = new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);
        factory.Services.GetRequiredService<ProjectHealthStore>()
            .Publish(new Dictionary<string, ProjectHealthCheck> { [upUrl] = new(ProjectHealthState.Up, checkedAt) });

        var list = await isolated.HealthService.ListAsync(Language.En, Ct);

        list.ShouldBe([
            new ProjectHealthDto(up.Slug, ProjectHealthState.Up, checkedAt),
            new ProjectHealthDto(notChecked.Slug, ProjectHealthState.Unknown, null),
        ]);
    }

    [Fact]
    public async Task Endpoint_Anonymous_ShowsTheStateButNeverTheUrl()
    {
        var command = NewCommand(Language.En) with { HealthUrl = "https://internal.example.com/health" };
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            (await scope.ServiceProvider.GetRequiredService<ProjectAdminService>().CreateAsync(command, Ct)).ShouldSucceed();
        }

        using var client = factory.CreateClient();
        var body = await client.GetStringAsync(new Uri("/api/projects/health?lang=en", UriKind.Relative), Ct);
        using var badLanguage = await client.GetAsync(new Uri("/api/projects/health?lang=de", UriKind.Relative), Ct);

        body.ShouldNotContain("internal.example.com");
        var project = JsonDocument.Parse(body).RootElement.EnumerateArray().Single(item => item.GetProperty("slug").GetString() == command.Slug);
        project.GetProperty("state").GetString().ShouldBe("unknown");
        project.GetProperty("checkedAt").ValueKind.ShouldBe(JsonValueKind.Null);
        badLanguage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        badLanguage.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task RegisteredClient_Redirect_IsNotFollowedAndTheTimeoutIsSet()
    {
        await using var server = await FakeFrontend.StartAsync(context =>
        {
            context.Response.StatusCode = StatusCodes.Status302Found;
            context.Response.Headers.Location = "/elsewhere";
            return Task.CompletedTask;
        });
        using var client = factory.Services.GetRequiredService<IHttpClientFactory>().CreateClient(ProjectHealthMonitor.HttpClientName);

        using var response = await client.PostAsJsonAsync(new Uri($"{server.Url}/internal/revalidate"), new { tags = Array.Empty<string>() }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        client.Timeout.ShouldBe(TimeSpan.FromSeconds(5));
    }
}
