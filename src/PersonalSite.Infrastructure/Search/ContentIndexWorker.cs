using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.FeatureManagement;
using PersonalSite.Application.Features;
using PersonalSite.Application.Search;

namespace PersonalSite.Infrastructure.Search;

/// <summary>
/// Does the jobs of <see cref="ContentIndexJobs"/> one after the other. Starts with a check of everything, because
/// the pages' text comes with a release and because jobs that were waiting when the app stopped are gone.
/// </summary>
public sealed partial class ContentIndexWorker(
    ContentIndexJobs jobs,
    IServiceScopeFactory scopes,
    ILogger<ContentIndexWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        jobs.Enqueue(ContentIndexJob.Everything(rebuild: false));

        await foreach (var job in jobs.ReadAllAsync(stoppingToken))
        {
            jobs.Finish(succeeded: await TryRunAsync(job, stoppingToken));
        }
    }

    private async Task<bool> TryRunAsync(ContentIndexJob job, CancellationToken ct)
    {
        try
        {
            // This service lives as long as the app, a DbContext only as long as one unit of work: a scope per job.
            await using var scope = scopes.CreateAsyncScope();
            if (await scope.ServiceProvider.GetRequiredService<IVariantFeatureManager>().NeedContentIndexAsync(ct))
            {
                await scope.ServiceProvider.GetRequiredService<ContentIndexer>().RunAsync(job, ct);
            }

            return true;
        }
        // An exception that leaves ExecuteAsync stops the whole API (BackgroundServiceExceptionBehavior.StopHost). A
        // search that misses the latest change is no reason for that; "re-index all" or the next start makes up for it.
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            LogJobFailed(exception, job.OwnerType, job.OwnerKey);
            return false;
        }
    }

    [LoggerMessage(LogLevel.Error, "A content index job failed ({OwnerType} {OwnerKey}, no key = everything); searches keep using what is stored")]
    private partial void LogJobFailed(Exception exception, Domain.Search.ContentOwnerType ownerType, string? ownerKey);
}
