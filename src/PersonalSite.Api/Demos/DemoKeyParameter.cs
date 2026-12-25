using System.Text.Json;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Api.Demos;

/// <summary>
/// Binds the <c>key</c> of a demo route to <see cref="DemoKey"/>, written as in the JSON (<c>cinema</c>, <c>gym</c>);
/// anything else answers 400. For the same reasons as <c>LanguageParameter</c>, the built-in enum binding is not used: it
/// would accept <c>1</c>, and <c>99</c> as a demo that doesn't exist.
/// </summary>
public readonly record struct DemoKeyParameter(DemoKey Value)
{
    private static readonly Dictionary<string, DemoKey> _keys =
        Enum.GetValues<DemoKey>().ToDictionary(key => JsonNamingPolicy.CamelCase.ConvertName(key.ToString()), StringComparer.Ordinal);

    public static IReadOnlyCollection<string> Codes => _keys.Keys;

    // Minimal APIs look for this signature to bind a custom type from a string.
    public static bool TryParse(string? value, out DemoKeyParameter result)
    {
        var known = _keys.TryGetValue(value ?? string.Empty, out var key);
        result = known ? new DemoKeyParameter(key) : default;
        return known;
    }
}
