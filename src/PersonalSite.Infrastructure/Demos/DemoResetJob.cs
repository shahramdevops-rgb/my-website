using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PersonalSite.Application.Demos;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Infrastructure.Demos;

/// <summary>
/// Resets the live demos every night, and fills them at the very first start (P6-T10). It doesn't sleep until 04:00: it
/// looks every few minutes whether a reset is due, so a restart, a failed attempt or a night offline needs no special case.
/// </summary>
public sealed partial class DemoResetJob(
    IServiceScopeFactory scopes,
    IOptions<DemoOptions> options,
    TimeProvider clock,
    ILogger<DemoResetJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.NightlyResetEnabled)
        {
            LogDisabled(logger);
            return;
        }

        using var timer = new PeriodicTimer(options.Value.CheckInterval, clock);
        do
        {
            await ResetDueAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task ResetDueAsync(CancellationToken ct)
    {
        try
        {
            // A DbContext lives for one unit of work, this service as long as the app: a scope per look.
            await using var scope = scopes.CreateAsyncScope();
            foreach (var key in await scope.ServiceProvider.GetRequiredService<DemoSandboxService>().ResetDueAsync(ct))
            {
                LogReset(logger, key);
            }
        }
        // Leaving ExecuteAsync with an exception would stop the whole API. The claim was rolled back with the rest, so the
        // reset is still due and the next look tries it again.
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            LogFailed(logger, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The demos are not reset by themselves (Demos:NightlyResetEnabled)")]
    private static partial void LogDisabled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Demo {Demo} is back in its starting state")]
    private static partial void LogReset(ILogger logger, DemoKey demo);

    [LoggerMessage(Level = LogLevel.Error, Message = "Resetting the demos failed; the next look tries again")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
