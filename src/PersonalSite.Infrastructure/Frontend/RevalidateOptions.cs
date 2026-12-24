namespace PersonalSite.Infrastructure.Frontend;

/// <summary>
/// Section <c>Revalidate</c>: how the API reaches the front-end's <c>/internal/revalidate</c> (P6-T6).
/// </summary>
public sealed class RevalidateOptions
{
    public const string SectionName = "Revalidate";

    /// <summary>The front-end also refuses to start with a shorter one (<c>src/lib/env.ts</c>).</summary>
    public const int SecretMinLength = 32;

    /// <summary>The front-end's own address on the internal network, e.g. <c>http://frontend:3000</c>.</summary>
    public string FrontendUrl { get; set; } = string.Empty;

    /// <summary>Known to the API and the front-end only: proves that a call to the hook comes from the API.</summary>
    public string Secret { get; set; } = string.Empty;

    /// <summary>How long a save waits for the front-end at most.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(3);

    internal bool HasValidUrl() =>
        Uri.TryCreate(FrontendUrl, UriKind.Absolute, out var url) && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps);
}
