using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace PersonalSite.Api.Demos;

/// <summary>
/// Who a demo visitor is, without an account or a server-side session (P6-T10): a random id in a cookie, so the demo
/// can say "this seat is held by <em>you</em>". It names a browser, not a person, and nothing is stored about it except
/// on the sandbox rows it touches, which are gone after the next reset. The id is that visitor's key to their seats:
/// never send it to another visitor.
/// </summary>
/// <remarks>
/// An endpoint that needs it declares a <see cref="DemoSession"/> parameter; Minimal APIs then call
/// <see cref="BindAsync"/>, which sets the cookie on the first visit. Endpoints that don't need it set no cookie.
/// </remarks>
public sealed partial record DemoSession(string Id)
{
    public const string CookieName = "demo-session";

    /// <summary>32 hex characters.</summary>
    public const int IdLength = 32;

    // A demo day; the sandbox is emptied every night anyway.
    private static readonly TimeSpan _lifetime = TimeSpan.FromDays(1);

    public static ValueTask<DemoSession> BindAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // The cookie is the visitor's to edit. Only our own format gets through, so no other text reaches the database.
        if (context.Request.Cookies[CookieName] is { } id && IdPattern().IsMatch(id))
        {
            return ValueTask.FromResult(new DemoSession(id));
        }

        // 128 random bits from the cryptographic generator: nobody guesses somebody else's id. (Not a UUID v7, whose
        // first half is the time.)
        var session = new DemoSession(Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(IdLength / 2)));
        context.Response.Cookies.Append(CookieName, session.Id, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = Infrastructure.Routes.Api + Infrastructure.Routes.Demos,
            MaxAge = _lifetime,
        });
        return ValueTask.FromResult(session);
    }

    [GeneratedRegex(@"^[0-9a-f]{32}\z", RegexOptions.CultureInvariant)]
    private static partial Regex IdPattern();
}
