using PersonalSite.Domain.Common;

namespace PersonalSite.Application.Search;

/// <summary>
/// The text of the pages that live in the front-end (About, Services, Decisions, Home, Contact) and of the résumé, in
/// every language. The front-end writes it into <c>Api/Content/site-text.{fa,en}.json</c> (<c>pnpm gen:content</c>, checked
/// by its tests), so the API can search these pages without asking the front-end for them.
/// </summary>
public sealed class SiteText
{
    public IReadOnlyList<SiteTextPage> Fa { get; set; } = [];

    public IReadOnlyList<SiteTextPage> En { get; set; } = [];

    public IReadOnlyList<SiteTextPage> Get(Language language) => language switch
    {
        Language.Fa => Fa,
        Language.En => En,
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Unsupported language."),
    };
}

/// <summary>One page; <paramref name="Path"/> is its address without the language.</summary>
public sealed record SiteTextPage(string Path, string Title, IReadOnlyList<SiteTextSection> Sections);

public sealed record SiteTextSection(string? Heading, string Text);
