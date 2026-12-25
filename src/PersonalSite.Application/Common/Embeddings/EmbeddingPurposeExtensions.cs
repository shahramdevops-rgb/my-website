using Microsoft.Extensions.AI;

namespace PersonalSite.Application.Common.Embeddings;

/// <summary>
/// The two ways this app creates embeddings. <see cref="IEmbeddingGenerator{TInput, TEmbedding}"/> has no notion of an
/// <see cref="EmbeddingPurpose"/>, so these methods pass it as an additional property; the generator refuses a call
/// without one. The vectors have length 1: their dot product is the cosine similarity.
/// </summary>
public static class EmbeddingPurposeExtensions
{
    /// <summary>Key of the <see cref="EmbeddingPurpose"/> in <see cref="EmbeddingGenerationOptions.AdditionalProperties"/>.</summary>
    public const string PurposeProperty = "purpose";

    /// <summary>The vector to search with.</summary>
    public static async Task<ReadOnlyMemory<float>> EmbedQuestionAsync(
        this IEmbeddingGenerator<string, Embedding<float>> generator, string question, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(generator);

        var embeddings = await generator.GenerateAsync([question], OptionsFor(EmbeddingPurpose.Question), ct);
        return embeddings[0].Vector;
    }

    /// <summary>The vectors to store, in the order of <paramref name="passages"/>.</summary>
    public static async Task<IReadOnlyList<ReadOnlyMemory<float>>> EmbedPassagesAsync(
        this IEmbeddingGenerator<string, Embedding<float>> generator, IReadOnlyList<string> passages, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(generator);

        var embeddings = await generator.GenerateAsync(passages, OptionsFor(EmbeddingPurpose.Passage), ct);
        return [.. embeddings.Select(embedding => embedding.Vector)];
    }

    private static EmbeddingGenerationOptions OptionsFor(EmbeddingPurpose purpose) =>
        new() { AdditionalProperties = new AdditionalPropertiesDictionary { [PurposeProperty] = purpose } };
}
