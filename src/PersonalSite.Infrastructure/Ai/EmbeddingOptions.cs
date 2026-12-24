namespace PersonalSite.Infrastructure.Ai;

/// <summary>
/// Section <c>Ai:Embeddings</c>. <see cref="ModelPath"/> is the directory with the model's files; a relative path is
/// resolved against the working directory, which is <c>/app</c> in the image (the Dockerfile puts the model there).
/// </summary>
public sealed class EmbeddingOptions
{
    public const string SectionName = "Ai:Embeddings";

    public string ModelPath { get; set; } = string.Empty;
}
