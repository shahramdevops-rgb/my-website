using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.FeatureManagement;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Common.Results;
using PersonalSite.Application.Features;

namespace PersonalSite.Application.Search;

/// <summary>The index in the admin panel: how it stands, and "re-index all".</summary>
public sealed class ContentIndexService(
    IAppDbContext db,
    ContentIndexJobs jobs,
    IVariantFeatureManager features,
    IEmbeddingGenerator<string, Embedding<float>> embeddings)
{
    public static readonly Error Disabled = new(
        "content_index.disabled", "No feature that needs the index is on (Ai.SemanticSearch, Ai.Chat).", ErrorKind.Conflict);

    public async Task<ContentIndexStatusDto> GetStatusAsync(CancellationToken ct)
    {
        // One query for the three numbers. The group is the whole table; an empty table has no group, hence the default.
        var totals = await db.ContentChunks
            .GroupBy(_ => 1)
            .Select(all => new
            {
                Chunks = all.Count(),
                // Every document has exactly one first chunk.
                Documents = all.Count(chunk => chunk.ChunkIndex == 0),
                UpdatedAt = (DateTimeOffset?)all.Max(chunk => chunk.UpdatedAt),
            })
            .SingleOrDefaultAsync(ct);

        return new ContentIndexStatusDto(
            IsEnabled: await features.NeedContentIndexAsync(ct),
            IsBusy: jobs.IsBusy,
            LastRunFailed: jobs.LastJobFailed,
            Model: embeddings.GetService<EmbeddingGeneratorMetadata>()?.DefaultModelId ?? string.Empty,
            Documents: totals?.Documents ?? 0,
            Chunks: totals?.Chunks ?? 0,
            UpdatedAt: totals?.UpdatedAt);
    }

    /// <summary>Computes every embedding again, in the background. Searches keep finding the old ones until then.</summary>
    public async Task<Result> RebuildAsync(CancellationToken ct)
    {
        if (!await features.NeedContentIndexAsync(ct))
        {
            return Disabled;
        }

        jobs.Enqueue(ContentIndexJob.Everything(rebuild: true));
        return Result.Success;
    }
}

/// <summary>
/// The state of the content index. <paramref name="UpdatedAt"/> is the last time a page or project was (re-)indexed, null
/// while the index is empty.
/// </summary>
public sealed record ContentIndexStatusDto(
    bool IsEnabled,
    bool IsBusy,
    bool LastRunFailed,
    string Model,
    int Documents,
    int Chunks,
    DateTimeOffset? UpdatedAt);
