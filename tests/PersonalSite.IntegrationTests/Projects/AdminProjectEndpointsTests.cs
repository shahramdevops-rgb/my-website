using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using PersonalSite.Api.Infrastructure;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Projects;

/// <summary>
/// <c>/api/admin/projects</c> over HTTP (P6-T4): the JSON shape the admin UI sees — enums as camelCase strings,
/// field errors as codes, status codes and Location. The use cases themselves are in ProjectAdminServiceTests.
/// </summary>
[Collection(AdminAccountTests.Name)]
public sealed class AdminProjectEndpointsTests(WebAppFactory factory)
{
    private const string _path = Routes.Api + Routes.Admin + Routes.Projects;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateGetUpdateDelete_ViaApi_RoundTripsWithStringEnums()
    {
        await using var admin = await TestUser.CreateAsync(factory, isAdmin: true);
        using var client = AdminClient(await admin.SignInAsync());
        var slug = $"test-{Guid.NewGuid():N}";

        using var created = await client.PostAsJsonAsync(_path, Body(slug, language: "en", status: "inProgress", demoKey: "gym"), Ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var project = await created.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var id = project.GetProperty("id").GetGuid();
        created.Headers.Location.ShouldBe(new Uri($"{_path}/{id}", UriKind.Relative));
        project.GetProperty("language").GetString().ShouldBe("en");
        project.GetProperty("status").GetString().ShouldBe("inProgress");
        project.GetProperty("demoKey").GetString().ShouldBe("gym");

        var update = Body(slug, language: null, status: "live", demoKey: null);
        using var updated = await client.PutAsJsonAsync($"{_path}/{id}", update, Ct);
        updated.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await updated.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetString().ShouldBe("live");

        using var deleted = await client.DeleteAsync(new Uri($"{_path}/{id}", UriKind.Relative), Ct);
        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var gone = await client.GetAsync(new Uri($"{_path}/{id}", UriKind.Relative), Ct);
        gone.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ProblemAsync(gone)).GetProperty("code").GetString().ShouldBe("project.not_found");
    }

    [Fact]
    public async Task FeatureAndReorder_ViaApi_AnswerNoContentOrTheErrorCode()
    {
        await using var admin = await TestUser.CreateAsync(factory, isAdmin: true);
        using var client = AdminClient(await admin.SignInAsync());
        using var created = await client.PostAsJsonAsync(_path, Body($"test-{Guid.NewGuid():N}", "en", "archived", demoKey: null), Ct);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();

        using var unfeatured = await client.PutAsJsonAsync($"{_path}/{id}/featured", new { isFeatured = false }, Ct);
        unfeatured.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var featured = await client.PutAsJsonAsync($"{_path}/{id}/featured", new { isFeatured = true }, Ct);
        featured.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ProblemAsync(featured)).GetProperty("code").GetString().ShouldBe("project.featured_archived");

        using var reordered = await client.PutAsJsonAsync($"{_path}/order", new { language = "en", ids = new[] { Guid.NewGuid() } }, Ct);
        reordered.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ProblemAsync(reordered)).GetProperty("code").GetString().ShouldBe("project.order_outdated");
    }

    [Fact]
    public async Task Create_InvalidFields_Returns400WithFieldCodes()
    {
        await using var admin = await TestUser.CreateAsync(factory, isAdmin: true);
        using var client = AdminClient(await admin.SignInAsync());

        using var response = await client.PostAsJsonAsync(_path, Body("Bad Slug!", language: "fa", status: "live", demoKey: null), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ProblemAsync(response);
        problem.GetProperty("code").GetString().ShouldBe("project.invalid");
        problem.GetProperty("errors").GetProperty("slug")[0].GetString().ShouldBe("invalid_slug");
    }

    [Theory]
    [InlineData("status", 1)]
    [InlineData("status", "Published")]
    [InlineData("language", "de")]
    public async Task Create_EnumOutsideItsValues_Returns400(string property, object value)
    {
        await using var admin = await TestUser.CreateAsync(factory, isAdmin: true);
        using var client = AdminClient(await admin.SignInAsync());
        var body = Body($"test-{Guid.NewGuid():N}", language: "en", status: "live", demoKey: null);
        body[property] = value;

        using var response = await client.PostAsJsonAsync(_path, body, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task List_PageSizeAboveTheMaximum_IsClamped()
    {
        await using var admin = await TestUser.CreateAsync(factory, isAdmin: true);
        using var client = AdminClient(await admin.SignInAsync());

        using var response = await client.GetAsync(new Uri($"{_path}?page=0&pageSize=5000", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        page.GetProperty("page").GetInt32().ShouldBe(1);
        page.GetProperty("pageSize").GetInt32().ShouldBe(100);
    }

    private static Dictionary<string, object?> Body(string slug, string? language, string status, string? demoKey)
    {
        var body = new Dictionary<string, object?>
        {
            ["slug"] = slug,
            ["title"] = "Cinema seat picking",
            ["summary"] = "Two buyers, one seat.",
            ["bodyMarkdown"] = "## Problem",
            ["status"] = status,
            ["isFeatured"] = false,
            ["liveUrl"] = null,
            ["sourceUrl"] = null,
            ["healthUrl"] = null,
            ["demoKey"] = demoKey,
            ["techStack"] = new[] { "dotnet", "postgresql" },
            ["coverImageId"] = null,
            ["startedOn"] = "2024-03-01",
            ["finishedOn"] = null,
        };
        if (language is not null)
        {
            body["language"] = language;
            body["translationGroup"] = null;
        }

        return body;
    }

    private static async Task<JsonElement> ProblemAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Ct);

    // Sends the admin's session cookie with every request. The test keeps its TestUser alive until it ends, and the
    // collection expects no admin left behind, so the account is deleted when the test disposes it.
    private HttpClient AdminClient(string cookie)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        return client;
    }
}
