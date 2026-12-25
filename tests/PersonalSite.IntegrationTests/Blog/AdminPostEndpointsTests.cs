using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using PersonalSite.Api.Infrastructure;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Blog;

/// <summary>
/// <c>/api/admin/posts</c> over HTTP (P7-T3): the JSON shape the editor sees, status codes and Location. The use cases
/// themselves are in PostAdminServiceTests.
/// </summary>
[Collection(AdminAccountTests.Name)]
public sealed class AdminPostEndpointsTests(WebAppFactory factory)
{
    private const string _path = Routes.Api + Routes.Admin + Routes.Posts;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreatePublishUpdateDelete_ViaApi_RoundTripsWithStringEnums()
    {
        await using var admin = await TestUser.CreateAsync(factory, isAdmin: true);
        using var client = AdminClient(await admin.SignInAsync());
        var body = Body($"test-{Guid.NewGuid():N}");

        using var created = await client.PostAsJsonAsync(_path, body, Ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var post = await JsonAsync(created);
        var id = post.GetProperty("id").GetGuid();
        created.Headers.Location.ShouldBe(new Uri($"{_path}/{id}", UriKind.Relative));
        post.GetProperty("language").GetString().ShouldBe("fa");
        post.GetProperty("status").GetString().ShouldBe("draft");
        post.GetProperty("growthStage").GetString().ShouldBe("evergreen");
        post.GetProperty("tags")[0].GetProperty("name").GetString().ShouldBe("کش");

        using var published = await client.PutAsJsonAsync($"{_path}/{id}/status", new { status = "published" }, Ct);
        published.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await JsonAsync(published)).GetProperty("publishedAt").GetDateTimeOffset().ShouldNotBe(default);

        body["excerpt"] = "";
        using var refused = await client.PutAsJsonAsync($"{_path}/{id}", body, Ct);
        refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await JsonAsync(refused)).GetProperty("errors").GetProperty("excerpt")[0].GetString().ShouldBe("required");

        using var deleted = await client.DeleteAsync(new Uri($"{_path}/{id}", UriKind.Relative), Ct);
        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var gone = await client.GetAsync(new Uri($"{_path}/{id}", UriKind.Relative), Ct);
        gone.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await JsonAsync(gone)).GetProperty("code").GetString().ShouldBe("post.not_found");
    }

    [Fact]
    public async Task ChangeStatus_UnfinishedDraft_Returns409WithTheMissingField()
    {
        await using var admin = await TestUser.CreateAsync(factory, isAdmin: true);
        using var client = AdminClient(await admin.SignInAsync());
        var body = Body($"test-{Guid.NewGuid():N}");
        body["bodyMarkdown"] = "";
        using var created = await client.PostAsJsonAsync(_path, body, Ct);
        var id = (await JsonAsync(created)).GetProperty("id").GetGuid();

        using var response = await client.PutAsJsonAsync($"{_path}/{id}/status", new { status = "published" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await JsonAsync(response);
        problem.GetProperty("code").GetString().ShouldBe("post.incomplete");
        problem.GetProperty("errors").GetProperty("bodyMarkdown")[0].GetString().ShouldBe("required");
    }

    [Theory]
    [InlineData("?lang=fa&status=draft&search=cache", HttpStatusCode.OK)]
    [InlineData("?status=Draft", HttpStatusCode.BadRequest)]
    [InlineData("?status=1", HttpStatusCode.BadRequest)]
    [InlineData("?lang=de", HttpStatusCode.BadRequest)]
    public async Task List_Filter_TakesOnlyTheValuesOfTheContract(string query, HttpStatusCode expected)
    {
        await using var admin = await TestUser.CreateAsync(factory, isAdmin: true);
        using var client = AdminClient(await admin.SignInAsync());

        using var response = await client.GetAsync(new Uri(_path + query, UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(expected);
    }

    [Fact]
    public async Task Dashboard_WithAPost_CountsIt()
    {
        await using var admin = await TestUser.CreateAsync(factory, isAdmin: true);
        using var client = AdminClient(await admin.SignInAsync());
        using var created = await client.PostAsJsonAsync(_path, Body($"test-{Guid.NewGuid():N}"), Ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var dashboard = await client.GetAsync(new Uri(Routes.Api + Routes.Admin + Routes.Dashboard, UriKind.Relative), Ct);

        (await JsonAsync(dashboard)).GetProperty("posts").GetInt32().ShouldBeGreaterThan(0);
    }

    private static Dictionary<string, object?> Body(string slug) => new()
    {
        ["language"] = "fa",
        ["translationGroup"] = null,
        ["slug"] = slug,
        ["title"] = "کش در .NET",
        ["excerpt"] = "چرا کش دروغ می‌گوید.",
        ["bodyMarkdown"] = "## چرا",
        ["growthStage"] = "evergreen",
        ["tags"] = new[] { new { slug = $"tag-{slug}", name = "کش" } },
        ["coverImageId"] = null,
        ["seoTitle"] = null,
        ["seoDescription"] = null,
        ["allowComments"] = true,
    };

    private static Task<JsonElement> JsonAsync(HttpResponseMessage response) => response.Content.ReadFromJsonAsync<JsonElement>(Ct);

    private HttpClient AdminClient(string cookie)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        return client;
    }
}
