using System.Net.Sockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PersonalSite.Application.Projects;

namespace PersonalSite.Infrastructure.Monitoring;

/// <summary>
/// Asks every watched project's health URL whether it is up: at start, then every <see cref="ProjectHealthOptions.Interval"/>
/// (P6-T8). Visitors read the stored answer, so a page never waits for another server.
/// </summary>
public sealed partial class ProjectHealthMonitor(
    IServiceScopeFactory scopes,
    IHttpClientFactory clients,
    ProjectHealthStore store,
    IOptions<ProjectHealthOptions> options,
    TimeProvider clock,
    ILogger<ProjectHealthMonitor> logger) : BackgroundService
{
    public const string HttpClientName = "project-health";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            LogDisabled(logger);
            return;
        }

        using var timer = new PeriodicTimer(options.Value.Interval, clock);
        do
        {
            await RunRoundAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>One round over all watched projects. Never throws, except when the app is stopping.</summary>
    private async Task RunRoundAsync(CancellationToken ct)
    {
        try
        {
            // This service lives as long as the app, a DbContext only as long as one unit of work: a scope per round.
            await using var scope = scopes.CreateAsyncScope();
            var urls = await scope.ServiceProvider.GetRequiredService<ProjectHealthService>().ListUrlsAsync(ct);
            await CheckAllAsync(urls, ct);
        }
        // An exception that leaves ExecuteAsync stops the whole API (BackgroundServiceExceptionBehavior.StopHost). A
        // database that is away for a moment must not do that: keep the last round and try again at the next tick.
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            LogRoundFailed(logger, exception);
        }
    }

    /// <summary>All at once, so a round takes as long as the slowest answer, then published together.</summary>
    internal async Task CheckAllAsync(IReadOnlyList<Uri> urls, CancellationToken ct)
    {
        var checks = await Task.WhenAll(urls.Select(url => CheckAsync(url, ct)));
        store.Publish(urls.Zip(checks).ToDictionary(pair => pair.First.OriginalString, pair => pair.Second));
    }

    private async Task<ProjectHealthCheck> CheckAsync(Uri url, CancellationToken ct)
    {
        var (state, reason) = await AskAsync(url, ct);

        // Only a change is news: a site that is down all day would otherwise write the same line every five minutes.
        // The host alone: a health path may be nobody else's business, and logs travel.
        if (state != store.Find(url.OriginalString)?.State)
        {
            LogChanged(logger, state == ProjectHealthState.Up ? LogLevel.Information : LogLevel.Warning, url.Host, state, reason);
        }

        return new ProjectHealthCheck(state, clock.GetUtcNow());
    }

    private async Task<(ProjectHealthState State, string Reason)> AskAsync(Uri url, CancellationToken ct)
    {
        // The factory hands out a new client each time but shares and renews the connections behind it: a client kept in
        // a field here would go on using the address DNS gave it on the first day.
        using var client = clients.CreateClient(HttpClientName);
        try
        {
            // Only the status counts: don't download the body.
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            return (response.IsSuccessStatusCode ? ProjectHealthState.Up : ProjectHealthState.Down, $"HTTP {(int)response.StatusCode}");
        }
        // HttpClient reports its own timeout as a cancellation; the app stopping is not one.
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return (ProjectHealthState.Down, "no answer in time");
        }
        catch (HttpRequestException exception)
        {
            return (IsOurSide(exception) ? ProjectHealthState.Unknown : ProjectHealthState.Down, exception.Message);
        }
    }

    /// <summary>
    /// No name lookup or no route: the request never left our network, so it says nothing about the project. Showing
    /// "down" would blame a healthy site for our own problem (ADR-018).
    /// </summary>
    private static bool IsOurSide(HttpRequestException exception) =>
        exception.HttpRequestError == HttpRequestError.NameResolutionError
        || exception.InnerException is SocketException
        {
            SocketErrorCode: SocketError.NetworkUnreachable or SocketError.NetworkDown or SocketError.HostUnreachable,
        };

    [LoggerMessage(Level = LogLevel.Information, Message = "Project health checks are off (ProjectHealth:Enabled)")]
    private static partial void LogDisabled(ILogger logger);

    [LoggerMessage(Message = "Project health check: {Host} is now {State} ({Reason})")]
    private static partial void LogChanged(ILogger logger, LogLevel level, string host, ProjectHealthState state, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "A round of project health checks failed; the last results stay")]
    private static partial void LogRoundFailed(ILogger logger, Exception exception);
}
