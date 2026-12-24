using System.Collections.Concurrent;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace PersonalSite.IntegrationTests.Infrastructure;

/// <summary>
/// A real web server on a free local port that stands in for Next.js and remembers what was sent to
/// <c>/internal/revalidate</c>. Real HTTP, unlike a mocked handler: the address, the headers and the timeout count too.
/// </summary>
public sealed class FakeFrontend : IAsyncDisposable
{
    private readonly WebApplication _app;

    private FakeFrontend(WebApplication app, ConcurrentQueue<Call> calls)
    {
        _app = app;
        Calls = calls;
        Url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
    }

    public string Url { get; }

    public ConcurrentQueue<Call> Calls { get; }

    /// <param name="answer">What the hook does after the call was recorded; null = 204, like the real one.</param>
    public static async Task<FakeFrontend> StartAsync(Func<HttpContext, Task>? answer = null)
    {
        var calls = new ConcurrentQueue<Call>();
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();
        app.MapPost("/internal/revalidate", async context =>
        {
            var body = await context.Request.ReadFromJsonAsync<Body>();
            calls.Enqueue(new Call(context.Request.Headers.Authorization.ToString(), body!.Tags));
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            if (answer is not null)
            {
                await answer(context);
            }
        });
        await app.StartAsync();
        return new FakeFrontend(app, calls);
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    public sealed record Call(string Authorization, IReadOnlyList<string> Tags);

    private sealed record Body(IReadOnlyList<string> Tags);
}
