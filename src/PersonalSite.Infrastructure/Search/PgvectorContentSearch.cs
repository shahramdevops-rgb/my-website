using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Search;
using PersonalSite.Domain.Common;
using PersonalSite.Infrastructure.Ai;
using PersonalSite.Infrastructure.Persistence;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace PersonalSite.Infrastructure.Search;

/// <summary>
/// Nearest chunks with pgvector's <c>&lt;=&gt;</c> (cosine distance = 1 − cosine similarity). The index on the column is
/// built for this operator; with another one PostgreSQL would silently read the whole table.
/// </summary>
public sealed class PgvectorContentSearch(AppDbContext db) : IContentVectorSearch
{
    public async Task<IReadOnlyList<ContentMatch>> FindNearestAsync(
        ReadOnlyMemory<float> question, Language language, int count, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        // As pgvector's own type: EF Core finds the database type of a parameter by its .NET type.
        var vector = new Vector(question);

        // Right after a release with a new model the old vectors are still there: comparing the two means nothing.
        var nearest = await db.ContentChunks
            .AsNoTracking()
            .Where(chunk => chunk.Language == language && chunk.Model == OnnxEmbeddingGenerator.ModelId)
            .OrderBy(chunk => chunk.Embedding.CosineDistance(vector))
            .Take(count)
            .Select(chunk => new
            {
                chunk.Title,
                chunk.Heading,
                chunk.Path,
                chunk.Text,
                Distance = chunk.Embedding.CosineDistance(vector),
            })
            .ToListAsync(ct);

        return [.. nearest.Select(row => new ContentMatch(row.Title, row.Heading, row.Path, row.Text, 1 - row.Distance))];
    }
}
