using Microsoft.FeatureManagement;

namespace PersonalSite.Application.Features;

public static class FeatureManagerExtensions
{
    // Every feature that searches the site's text by meaning.
    private static readonly string[] _needContentIndex = [FeatureFlags.AiSemanticSearch, FeatureFlags.AiChat];

    /// <summary>
    /// Whether anything searches the content index. If nothing does, it is not kept up to date either: the embedding
    /// model costs about 200 MB of memory from its first use on. Switched on later, the next start fills the index.
    /// </summary>
    public static async Task<bool> NeedContentIndexAsync(this IVariantFeatureManager features, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(features);

        foreach (var flag in _needContentIndex)
        {
            if (await features.IsEnabledAsync(flag, ct))
            {
                return true;
            }
        }

        return false;
    }
}
