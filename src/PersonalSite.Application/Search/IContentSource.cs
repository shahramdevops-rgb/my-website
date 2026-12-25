using PersonalSite.Domain.Search;

namespace PersonalSite.Application.Search;

/// <summary>
/// Where a kind of public text comes from. One implementation per <see cref="ContentOwnerType"/>; the blog adds its own
/// (P7), and nothing else about indexing changes.
/// </summary>
public interface IContentSource
{
    ContentOwnerType OwnerType { get; }

    /// <summary>
    /// The documents as they are now, in every language; with <paramref name="ownerKey"/> only that one's. Nothing for
    /// a key means it is not public any more, and its chunks are removed.
    /// </summary>
    Task<IReadOnlyList<ContentDocument>> ReadAsync(string? ownerKey, CancellationToken ct);
}
