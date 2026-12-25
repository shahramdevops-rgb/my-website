using PersonalSite.Domain.Common;
using PersonalSite.Domain.Search;

namespace PersonalSite.Application.Search;

/// <summary>
/// One page or project in one language, as the index reads it: plain text in sections. <paramref name="Path"/> is its
/// address without the language.
/// </summary>
public sealed record ContentDocument(
    ContentOwnerType OwnerType,
    string OwnerKey,
    Language Language,
    string Title,
    string Path,
    IReadOnlyList<ContentSection> Sections);

/// <summary>
/// A part of a document that makes sense on its own. <paramref name="Anchor"/> is the id of its heading on the page, if
/// it has one, so a link can lead straight to it.
/// </summary>
public sealed record ContentSection(string? Heading, string? Anchor, string Text);
