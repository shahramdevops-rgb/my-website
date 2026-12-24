using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PersonalSite.Application.Common.Caching;
using PersonalSite.Infrastructure.Frontend;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Frontend;

/// <summary>The API's side of the revalidation hook (P6-T6), over real HTTP against a fake front-end.</summary>
public sealed class HttpFrontendRevalidatorTests
{
    private const string _secret = "a-test-secret-that-is-long-enough-0123456789";

    [Fact]
    public async Task Revalidate_ReachableFrontend_PostsTagsWithTheSecret()
    {
        await using var frontend = await FakeFrontend.StartAsync();
        var log = new RecordingLogger();
        using var revalidator = Revalidator(frontend.Url, log);
        var id = Guid.Parse("0192F0C1-0000-7000-8000-00000000ABCD");

        await revalidator.RevalidateAsync(CacheTags.Projects, CacheTags.Project(id));

        var call = frontend.Calls.ShouldHaveSingleItem();
        call.Authorization.ShouldBe($"Bearer {_secret}");
        call.Tags.ShouldBe(["projects", "project:0192f0c1-0000-7000-8000-00000000abcd"]);
        log.Warnings.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(StatusCodes.Status401Unauthorized)]
    [InlineData(StatusCodes.Status500InternalServerError)]
    [InlineData(StatusCodes.Status302Found)]
    public async Task Revalidate_FrontendRefuses_LogsAWarningAndReturns(int status)
    {
        await using var frontend = await FakeFrontend.StartAsync(context =>
        {
            context.Response.StatusCode = status;
            context.Response.Headers.Location = "/";
            return Task.CompletedTask;
        });
        var log = new RecordingLogger();
        using var revalidator = Revalidator(frontend.Url, log);

        await revalidator.RevalidateAsync(CacheTags.Blog);

        log.Warnings.ShouldHaveSingleItem().ShouldContain($"blog: HTTP {status}");
    }

    [Fact]
    public async Task Revalidate_FrontendHangs_GivesUpAfterTheTimeout()
    {
        await using var frontend = await FakeFrontend.StartAsync(context =>
            Task.Delay(TimeSpan.FromSeconds(30), context.RequestAborted).ContinueWith(_ => { }, TaskScheduler.Default));
        var log = new RecordingLogger();
        using var revalidator = Revalidator(frontend.Url, log);
        var clock = Stopwatch.StartNew();

        await revalidator.RevalidateAsync(CacheTags.Projects);

        clock.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(10));
        log.Warnings.ShouldHaveSingleItem().ShouldContain("projects");
    }

    [Fact]
    public async Task Revalidate_FrontendDown_LogsAWarningAndReturns()
    {
        string url;
        await using (var frontend = await FakeFrontend.StartAsync())
        {
            url = frontend.Url;
        }

        var log = new RecordingLogger();
        using var revalidator = Revalidator(url, log);

        await revalidator.RevalidateAsync(CacheTags.Projects);

        log.Warnings.ShouldHaveSingleItem().ShouldNotContain(_secret);
    }

    private static HttpFrontendRevalidator Revalidator(string url, ILogger<HttpFrontendRevalidator> log) => new(
        Options.Create(new RevalidateOptions { FrontendUrl = url, Secret = _secret, Timeout = TimeSpan.FromSeconds(1) }), log);

    private sealed class RecordingLogger : ILogger<HttpFrontendRevalidator>
    {
        public List<string> Warnings { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                Warnings.Add(formatter(state, exception));
            }
        }
    }
}
