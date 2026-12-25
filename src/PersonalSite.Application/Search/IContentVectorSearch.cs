using PersonalSite.Domain.Common;

namespace PersonalSite.Application.Search;

/// <summary>
/// Finds the chunks whose meaning is nearest to a vector. An interface because "nearest" is an operator of the
/// database's vector extension, which this layer doesn't know (rules.md §4).
/// </summary>
public interface IContentVectorSearch
{
    /// <summary>
    /// The <paramref name="count"/> nearest chunks of one language, best first. The <paramref name="question"/> comes from
    /// <c>EmbedQuestionAsync</c>: a vector made as a passage finds worse results.
    /// </summary>
    Task<IReadOnlyList<ContentMatch>> FindNearestAsync(
        ReadOnlyMemory<float> question, Language language, int count, CancellationToken ct);
}

/// <summary>
/// A chunk that was found. <paramref name="Similarity"/> is the cosine similarity: 1 = the same direction. Only its order
/// means something, this model gives even unrelated texts about 0.8.
/// </summary>
public sealed record ContentMatch(string Title, string? Heading, string Path, string Text, double Similarity);
