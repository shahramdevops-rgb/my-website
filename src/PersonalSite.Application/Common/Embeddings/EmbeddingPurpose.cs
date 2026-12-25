namespace PersonalSite.Application.Common.Embeddings;

/// <summary>
/// What a text is embedded for. The model was trained on pairs of question and passage and has to be told which of the
/// two it gets; without it the search still works, only worse, and nothing would show it.
/// </summary>
public enum EmbeddingPurpose
{
    /// <summary>What a visitor asks or searches for.</summary>
    Question,

    /// <summary>A piece of the site's content that a question may find.</summary>
    Passage,
}
