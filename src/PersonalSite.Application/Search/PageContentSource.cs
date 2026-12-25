using Microsoft.Extensions.Options;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Search;

namespace PersonalSite.Application.Search;

/// <summary>The pages whose text ships with the code. They change only with a release.</summary>
public sealed class PageContentSource(IOptions<SiteText> siteText) : IContentSource
{
    public ContentOwnerType OwnerType => ContentOwnerType.Page;

    public Task<IReadOnlyList<ContentDocument>> ReadAsync(string? ownerKey, CancellationToken ct)
    {
        IReadOnlyList<ContentDocument> documents =
        [
            .. from language in Enum.GetValues<Language>()
               from page in siteText.Value.Get(language)
               where ownerKey is null || page.Path == ownerKey
               select new ContentDocument(
                   ContentOwnerType.Page,
                   page.Path,
                   language,
                   page.Title,
                   page.Path,
                   [.. page.Sections.Select(section => new ContentSection(section.Heading, Anchor: null, section.Text))]),
        ];
        return Task.FromResult(documents);
    }
}
