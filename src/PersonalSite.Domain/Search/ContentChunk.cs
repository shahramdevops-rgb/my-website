using PersonalSite.Domain.Common;

namespace PersonalSite.Domain.Search;

/// <summary>
/// A piece of the site's public text with its embedding, so that a question can find it by meaning (P12-T2). Derived
/// data: the page or project it was cut from is the truth, and every chunk can be deleted and made again at any time.
/// It carries its title and address, so an answer can name and link its source without another query.
/// </summary>
public sealed class ContentChunk : Entity
{
    public const int OwnerKeyMaxLength = 100;
    public const int TitleMaxLength = 200;
    public const int ModelMaxLength = 100;

    /// <summary>A SHA-256 in hexadecimal.</summary>
    public const int InputHashLength = 64;

    // For EF Core only: it sets the properties itself. Code creates chunks through Create().
    private ContentChunk()
    {
    }

    public ContentOwnerType OwnerType { get; private set; }

    /// <summary>Which page or project: a page's path, a project's id.</summary>
    public string OwnerKey { get; private set; } = string.Empty;

    public Language Language { get; private set; }

    /// <summary>Position in the owner's text, from 0.</summary>
    public int ChunkIndex { get; private set; }

    /// <summary>The page's or project's title.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>
    /// The heading above this piece, if it has one. No maximum, like <see cref="Path"/> and <see cref="Text"/>: an unusually
    /// long heading in a case study must not stop the index.
    /// </summary>
    public string? Heading { get; private set; }

    /// <summary>The address without the language (<c>/projects/gym#problem</c>): the front-end's links add it.</summary>
    public string Path { get; private set; } = string.Empty;

    public string Text { get; private set; } = string.Empty;

    /// <summary>The embedding model. Vectors of two models can't be compared, so a search needs them all from one.</summary>
    public string Model { get; private set; } = string.Empty;

    /// <summary>
    /// Fingerprint of the model and the exact text it read. While it stays the same the embedding is up to date, so a
    /// restart computes nothing; a new model or a new way of cutting the text changes it.
    /// </summary>
    public string InputHash { get; private set; } = string.Empty;

    /// <summary>The meaning of the text as a point in space; length 1.</summary>
    public ReadOnlyMemory<float> Embedding { get; private set; }

    public static ContentChunk Create(
        ContentOwnerType ownerType,
        string ownerKey,
        Language language,
        int chunkIndex,
        string title,
        string? heading,
        string path,
        string text,
        string model,
        string inputHash,
        ReadOnlyMemory<float> embedding)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(chunkIndex);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (embedding.IsEmpty)
        {
            throw new ArgumentException("A chunk needs its embedding.", nameof(embedding));
        }

        return new ContentChunk
        {
            OwnerType = ownerType,
            OwnerKey = Guard.Text(ownerKey, OwnerKeyMaxLength),
            Language = language,
            ChunkIndex = chunkIndex,
            Title = Guard.Text(title, TitleMaxLength),
            Heading = heading,
            Path = path,
            Text = text,
            Model = Guard.Text(model, ModelMaxLength),
            InputHash = Guard.Text(inputHash, InputHashLength),
            Embedding = embedding,
        };
    }
}
