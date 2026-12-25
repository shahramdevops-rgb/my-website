using PersonalSite.Application.Search;

namespace PersonalSite.Api.Configuration;

/// <summary>
/// Reads the text of the front-end's pages (P12-T2) from <c>Content/site-text.{fa,en}.json</c> into <see cref="SiteText"/>.
/// The files are generated (<c>pnpm gen:content</c>), and the front-end's tests fail while they are out of date.
/// </summary>
public static class SiteTextLoader
{
    public static IServiceCollection AddSiteText(this IServiceCollection services)
    {
        services.AddOptions<SiteText>()
            .Configure<IHostEnvironment>((text, environment) =>
            {
                text.Fa = ContentFiles.Read<SiteTextFile>(environment, "site-text", "fa").Pages;
                text.En = ContentFiles.Read<SiteTextFile>(environment, "site-text", "en").Pages;
            })
            .Validate(text => text.Fa.Count > 0 && text.En.Count > 0, "The site-text files contain no pages.")
            .ValidateOnStart();

        return services;
    }

    private sealed record SiteTextFile(IReadOnlyList<SiteTextPage> Pages);
}
