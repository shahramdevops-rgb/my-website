using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Common.Embeddings;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Search;

namespace PersonalSite.Application.Search;

/// <summary>
/// Makes the stored chunks match the site's public text. It compares instead of believing: whatever happened before (a
/// lost job, a release with new texts, a new model), one run ends in the right state, and a run with nothing to do
/// never touches the model. Only the background worker calls it, one job at a time.
/// </summary>
public sealed partial class ContentIndexer(
    IAppDbContext db,
    IEnumerable<IContentSource> sources,
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    ILogger<ContentIndexer> logger)
{
    // Known without loading the model.
    private readonly string _model = embeddings.GetRequiredService<EmbeddingGeneratorMetadata>().DefaultModelId
        ?? throw new InvalidOperationException("The embedding generator does not name its model.");

    public async Task RunAsync(ContentIndexJob job, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(job);

        foreach (var source in sources.Where(source => job.OwnerKey is null || source.OwnerType == job.OwnerType))
        {
            var documents = await source.ReadAsync(job.OwnerKey, ct);
            foreach (var document in documents)
            {
                await UpdateAsync(document, job.Rebuild, ct);
            }

            await RemoveOthersAsync(source.OwnerType, job.OwnerKey, documents, ct);
        }
    }

    private async Task UpdateAsync(ContentDocument document, bool rebuild, CancellationToken ct)
    {
        var passages = ContentChunker.Split(document);
        var stored = db.ContentChunks.Where(chunk =>
            chunk.OwnerType == document.OwnerType && chunk.OwnerKey == document.OwnerKey && chunk.Language == document.Language);

        if (!rebuild)
        {
            // The path is not part of what the model reads, but a new slug has to reach the links.
            var before = await stored
                .OrderBy(chunk => chunk.ChunkIndex)
                .Select(chunk => new { chunk.InputHash, chunk.Path })
                .ToListAsync(ct);
            if (before.SequenceEqual(passages.Select(passage => new { InputHash = passage.InputHash(_model), passage.Path })))
            {
                return;
            }
        }

        // The slow part first and outside any transaction: until the save below, searches find the old chunks.
        var vectors = await embeddings.EmbedPassagesAsync([.. passages.Select(passage => passage.EmbeddingInput)], ct);

        // Old out and new in with one SaveChanges, so in one transaction: a search sees the one or the other, never half.
        db.ContentChunks.RemoveRange(await stored.ToListAsync(ct));
        db.ContentChunks.AddRange(passages.Zip(vectors, (passage, vector) => (passage, vector)).Select((item, index) => ContentChunk.Create(
            document.OwnerType,
            document.OwnerKey,
            document.Language,
            index,
            item.passage.Title,
            item.passage.Heading,
            item.passage.Path,
            item.passage.Text,
            _model,
            item.passage.InputHash(_model),
            item.vector)));
        await db.SaveChangesAsync(ct);

        LogIndexed(document.OwnerType, document.OwnerKey, document.Language, passages.Count);
    }

    /// <summary>Removes what the source no longer has: a deleted project, a page that was taken off the site.</summary>
    private async Task RemoveOthersAsync(ContentOwnerType type, string? ownerKey, IReadOnlyList<ContentDocument> documents, CancellationToken ct)
    {
        var stored = await db.ContentChunks
            .Where(chunk => chunk.OwnerType == type && (ownerKey == null || chunk.OwnerKey == ownerKey))
            .Select(chunk => new { chunk.OwnerKey, chunk.Language })
            .Distinct()
            .ToListAsync(ct);

        foreach (var gone in stored.Except(documents.Select(document => new { document.OwnerKey, document.Language })))
        {
            await db.ContentChunks
                .Where(chunk => chunk.OwnerType == type && chunk.OwnerKey == gone.OwnerKey && chunk.Language == gone.Language)
                .ExecuteDeleteAsync(ct);
            LogRemoved(type, gone.OwnerKey, gone.Language);
        }
    }

    [LoggerMessage(LogLevel.Information, "Content index: {OwnerType} {OwnerKey} ({Language}) now has {Chunks} chunks")]
    private partial void LogIndexed(ContentOwnerType ownerType, string ownerKey, Language language, int chunks);

    [LoggerMessage(LogLevel.Information, "Content index: {OwnerType} {OwnerKey} ({Language}) removed")]
    private partial void LogRemoved(ContentOwnerType ownerType, string ownerKey, Language language);
}
