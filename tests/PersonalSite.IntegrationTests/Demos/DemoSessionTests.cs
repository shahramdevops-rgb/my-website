using Microsoft.AspNetCore.Http;
using PersonalSite.Api.Demos;

namespace PersonalSite.IntegrationTests.Demos;

/// <summary>The demo visitor's cookie (P6-T10). No endpoint needs it before the cinema demo, so it is bound directly.</summary>
public sealed class DemoSessionTests
{
    [Fact]
    public async Task Bind_FirstVisit_SetsARandomIdOnlyForTheDemos()
    {
        var (first, cookie) = await BindAsync(null);
        var (second, _) = await BindAsync(null);

        first.Id.Length.ShouldBe(DemoSession.IdLength);
        second.Id.ShouldNotBe(first.Id);
        cookie.ShouldStartWith($"{DemoSession.CookieName}={first.Id};");
        foreach (var attribute in (string[])["httponly", "secure", "samesite=strict", "path=/api/demos", "max-age=86400"])
        {
            cookie.ShouldContain(attribute, Case.Insensitive);
        }
    }

    [Fact]
    public async Task Bind_NextVisit_KeepsTheIdAndSetsNoCookie()
    {
        const string id = "0123456789abcdef0123456789abcdef";

        var (session, cookie) = await BindAsync(id);

        session.Id.ShouldBe(id);
        cookie.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("x")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF")]
    [InlineData("0123456789abcdef0123456789abcdef0")]
    [InlineData("<script>alert(1)</script>0123456")]
    public async Task Bind_EditedCookie_IsReplaced(string value)
    {
        var (session, cookie) = await BindAsync(value);

        session.Id.ShouldNotBe(value);
        cookie.ShouldContain(session.Id);
    }

    private static async Task<(DemoSession Session, string SetCookie)> BindAsync(string? cookie)
    {
        var context = new DefaultHttpContext();
        if (cookie is not null)
        {
            context.Request.Headers.Cookie = $"{DemoSession.CookieName}={cookie}";
        }

        return (await DemoSession.BindAsync(context), context.Response.Headers.SetCookie.ToString());
    }
}
