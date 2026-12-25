using System.Text.Json;

namespace PersonalSite.Api.Infrastructure;

/// <summary>
/// Binds a query or route value to an enum, written as in the JSON (<c>cinema</c>, <c>published</c>); anything else answers
/// 400. For the same reasons as <see cref="LanguageParameter"/>, the built-in enum binding is not used: it would accept
/// <c>1</c>, and <c>99</c> as a value that doesn't exist. The OpenAPI document lists the allowed values (AddApi).
/// </summary>
public readonly record struct EnumParameter<TEnum>(TEnum Value)
    where TEnum : struct, Enum
{
    private static readonly Dictionary<string, TEnum> _values =
        Enum.GetValues<TEnum>().ToDictionary(value => JsonNamingPolicy.CamelCase.ConvertName(value.ToString()), StringComparer.Ordinal);

    // Minimal APIs look for this signature, on the type itself, to bind a custom type from a string.
#pragma warning disable CA1000 // The rule spares callers from writing the type argument; the only caller here is the framework.
    public static bool TryParse(string? value, out EnumParameter<TEnum> result)
    {
        var known = _values.TryGetValue(value ?? string.Empty, out var parsed);
        result = known ? new EnumParameter<TEnum>(parsed) : default;
        return known;
    }
#pragma warning restore CA1000
}
