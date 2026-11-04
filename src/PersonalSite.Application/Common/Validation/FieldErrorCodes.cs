using FluentValidation.Results;
using PersonalSite.Application.Common.Results;

namespace PersonalSite.Application.Common.Validation;

/// <summary>
/// Codes for what is wrong with one input field (<see cref="Error.Fields"/>). Shared by every form; the admin UI
/// maps each to a localized message. Stable once released, like the error codes themselves.
/// </summary>
public static class FieldErrorCodes
{
    public const string Required = "required";
    public const string TooLong = "too_long";
    public const string TooMany = "too_many";
    public const string InvalidValue = "invalid_value";
    public const string InvalidSlug = "invalid_slug";
    public const string InvalidUrl = "invalid_url";
    public const string HttpsRequired = "https_required";
    public const string UnknownTech = "unknown_tech";
    public const string FeaturedArchived = "featured_archived";
    public const string PeriodReversed = "period_reversed";
    public const string NotFound = "not_found";
    public const string Taken = "taken";
    public const string Exists = "exists";

    /// <summary>
    /// A failed FluentValidation result as an <see cref="Error"/>: each property (camelCase, as in the JSON, e.g.
    /// <c>techStack[2]</c>) with the error codes of its failed rules.
    /// </summary>
    public static Error ToError(this ValidationResult result, string code, string message)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new Error(
            code,
            message,
            ErrorKind.Validation,
            result.Errors
                .GroupBy(failure => CamelCase(failure.PropertyName))
                .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorCode).Distinct().ToArray()));
    }

    private static string CamelCase(string name) =>
        name.Length == 0 ? name : string.Concat(char.ToLowerInvariant(name[0]).ToString(), name[1..]);
}
