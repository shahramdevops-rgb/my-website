using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PersonalSite.Application.Projects;
using PersonalSite.Infrastructure.Monitoring;

namespace PersonalSite.UnitTests.Monitoring;

/// <summary>What a health URL's answer means, with a fake network (P6-T8).</summary>
public sealed class ProjectHealthMonitorTests
{
    private static readonly Uri _one = new("https://one.example.com/health");
    private static readonly Uri _two = new("https://two.example.com/health");
    private static readonly DateTimeOffset _now = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);

    private readonly ProjectHealthStore _store = new();
    private readonly RecordingLogger _logger = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(HttpStatusCode.OK, ProjectHealthState.Up)]
    [InlineData(HttpStatusCode.NoContent, ProjectHealthState.Up)]
    // The real client doesn't follow redirects: a redirect to a login page is no proof of health.
    [InlineData(HttpStatusCode.Found, ProjectHealthState.Down)]
    [InlineData(HttpStatusCode.NotFound, ProjectHealthState.Down)]
    [InlineData(HttpStatusCode.ServiceUnavailable, ProjectHealthState.Down)]
    public async Task CheckAll_AnAnswer_Only2xxIsUp(HttpStatusCode status, ProjectHealthState expected)
    {
        await Monitor(_ => Answer(status)).CheckAllAsync([_one], Ct);

        _store.Find(_one.OriginalString).ShouldBe(new ProjectHealthCheck(expected, _now));
    }

    [Fact]
    public async Task CheckAll_NoAnswerInTime_IsDown()
    {
        var monitor = Monitor(
            async (_, ct) =>
            {
                await Task.Delay(Timeout.Infinite, ct);
                return new HttpResponseMessage(HttpStatusCode.OK);
            },
            timeout: TimeSpan.FromMilliseconds(50));

        await monitor.CheckAllAsync([_one], Ct);

        _store.Find(_one.OriginalString)!.State.ShouldBe(ProjectHealthState.Down);
    }

    public static TheoryData<HttpRequestException, ProjectHealthState> Failures => new()
    {
        { new(HttpRequestError.ConnectionError, "refused", new SocketException((int)SocketError.ConnectionRefused)), ProjectHealthState.Down },
        { new(HttpRequestError.SecureConnectionError, "certificate expired"), ProjectHealthState.Down },
        // The request never left our network: nothing is known about the project.
        { new(HttpRequestError.NameResolutionError, "no DNS", new SocketException((int)SocketError.HostNotFound)), ProjectHealthState.Unknown },
        { new(HttpRequestError.ConnectionError, "no route", new SocketException((int)SocketError.NetworkUnreachable)), ProjectHealthState.Unknown },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task CheckAll_NoConnection_BlamesTheProjectOnlyWhenItWasReached(HttpRequestException failure, ProjectHealthState expected)
    {
        await Monitor(_ => throw failure).CheckAllAsync([_one], Ct);

        _store.Find(_one.OriginalString)!.State.ShouldBe(expected);
    }

    [Fact]
    public async Task CheckAll_NextRound_ReplacesTheLastOneAndForgetsRemovedUrls()
    {
        var status = HttpStatusCode.OK;
        var monitor = Monitor(_ => Answer(status));
        await monitor.CheckAllAsync([_one, _two], Ct);

        status = HttpStatusCode.BadGateway;
        await monitor.CheckAllAsync([_two], Ct);

        _store.Find(_two.OriginalString)!.State.ShouldBe(ProjectHealthState.Down);
        _store.Find(_one.OriginalString).ShouldBeNull();
    }

    [Fact]
    public async Task CheckAll_SameStateAgain_LogsOnlyTheChange()
    {
        var status = HttpStatusCode.ServiceUnavailable;
        var monitor = Monitor(_ => Answer(status));
        await monitor.CheckAllAsync([_one], Ct);
        await monitor.CheckAllAsync([_one], Ct);
        status = HttpStatusCode.OK;
        await monitor.CheckAllAsync([_one], Ct);

        _logger.Entries.ShouldBe([
            (LogLevel.Warning, "Project health check: one.example.com is now Down (HTTP 503)"),
            (LogLevel.Information, "Project health check: one.example.com is now Up (HTTP 200)"),
        ]);
    }

    [Fact]
    public async Task CheckAll_AppIsStopping_StopsWithoutCallingAnythingDown()
    {
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var monitor = Monitor(async (_, ct) =>
        {
            await stopping.CancelAsync();
            ct.ThrowIfCancellationRequested();
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        await Should.ThrowAsync<OperationCanceledException>(() => monitor.CheckAllAsync([_one], stopping.Token));

        _store.Find(_one.OriginalString).ShouldBeNull();
    }

    [Fact]
    public async Task Run_DatabaseIsAway_KeepsTheLastRoundAndTriesAgain()
    {
        await Monitor(_ => Answer(HttpStatusCode.OK)).CheckAllAsync([_one], Ct);
        var rounds = 0;
        var secondRound = new TaskCompletionSource();
        var scopes = Substitute.For<IServiceScopeFactory>();
        scopes.CreateScope().Returns(_ =>
        {
            if (Interlocked.Increment(ref rounds) == 2)
            {
                secondRound.SetResult();
            }

            throw new InvalidOperationException("database is away");
        });
        using var monitor = Monitor(_ => Answer(HttpStatusCode.OK), scopes: scopes, interval: TimeSpan.FromMilliseconds(20));

        await monitor.StartAsync(Ct);
        await secondRound.Task.WaitAsync(TimeSpan.FromSeconds(10), Ct);

        monitor.ExecuteTask!.IsFaulted.ShouldBeFalse();
        await monitor.StopAsync(Ct);
        _store.Find(_one.OriginalString)!.State.ShouldBe(ProjectHealthState.Up);
    }

    [Fact]
    public async Task Run_Disabled_ChecksNothing()
    {
        var scopes = Substitute.For<IServiceScopeFactory>();
        using var monitor = Monitor(_ => Answer(HttpStatusCode.OK), scopes: scopes, enabled: false);

        await monitor.StartAsync(Ct);
        await monitor.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10), Ct);

        scopes.DidNotReceive().CreateScope();
    }

    private static HttpResponseMessage Answer(HttpStatusCode status) => new(status);

    private ProjectHealthMonitor Monitor(Func<HttpRequestMessage, HttpResponseMessage> answer, IServiceScopeFactory? scopes = null, TimeSpan? interval = null, bool enabled = true) =>
        Monitor((request, _) => Task.FromResult(answer(request)), scopes: scopes, interval: interval, enabled: enabled);

    private ProjectHealthMonitor Monitor(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer,
        TimeSpan? timeout = null,
        IServiceScopeFactory? scopes = null,
        TimeSpan? interval = null,
        bool enabled = true)
    {
        var clients = Substitute.For<IHttpClientFactory>();
        clients.CreateClient(ProjectHealthMonitor.HttpClientName)
            .Returns(_ => new HttpClient(new FakeNetwork(answer)) { Timeout = timeout ?? TimeSpan.FromSeconds(5) });
        var options = new ProjectHealthOptions { Enabled = enabled, Interval = interval ?? TimeSpan.FromMinutes(5) };
        return new ProjectHealthMonitor(
            scopes ?? Substitute.For<IServiceScopeFactory>(), clients, _store, Options.Create(options), new FixedClock(), _logger);
    }

    private sealed class FakeNetwork(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            answer(request, cancellationToken);
    }

    /// <summary>A fixed "now"; its timers are the system's, so the monitor's loop really ticks.</summary>
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private sealed class RecordingLogger : ILogger<ProjectHealthMonitor>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception)));
    }
}
