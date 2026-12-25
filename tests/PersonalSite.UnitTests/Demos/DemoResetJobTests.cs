using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PersonalSite.Application.Demos;
using PersonalSite.Infrastructure.Demos;

namespace PersonalSite.UnitTests.Demos;

/// <summary>The loop around the nightly reset (P6-T10); what a reset does is tested on a real database.</summary>
public sealed class DemoResetJobTests
{
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopes = Substitute.For<IServiceScopeFactory>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Run_DatabaseAway_TriesAgainAndNeverStopsTheApi()
    {
        var attempts = 0;
        var second = new TaskCompletionSource();
        _scopes.CreateScope().Returns(_ =>
        {
            if (Interlocked.Increment(ref attempts) == 2)
            {
                second.SetResult();
            }

            throw new InvalidOperationException("The database is away.");
        });
        using var job = Job(new DemoOptions { CheckInterval = TimeSpan.FromMilliseconds(10) });

        await job.StartAsync(Ct);
        await second.Task.WaitAsync(_patience, Ct);

        job.ExecuteTask!.IsCompleted.ShouldBeFalse();
        await job.StopAsync(Ct);
    }

    [Fact]
    public async Task Run_Disabled_NeverTouchesTheDatabase()
    {
        using var job = Job(new DemoOptions { NightlyResetEnabled = false });

        await job.StartAsync(Ct);
        await job.ExecuteTask!.WaitAsync(_patience, Ct);

        _scopes.DidNotReceive().CreateScope();
    }

    private DemoResetJob Job(DemoOptions options) =>
        new(_scopes, Options.Create(options), TimeProvider.System, NullLogger<DemoResetJob>.Instance);
}
