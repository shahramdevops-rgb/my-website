using System.Text.Json;
using System.Text.Json.Serialization;

namespace PersonalSite.Api.Configuration;

/// <summary>
/// Reads the JSON files that ship with the app: <c>Content/{name}.{language}.json</c> under the content root. They are read
/// once, at startup (options with <c>ValidateOnStart</c>), so a broken file stops the app with a message naming it.
/// </summary>
public static class ContentFiles
{
    public const string DirectoryName = "Content";

    // Strict on purpose: a typo in a property name, a missing field or a null where text is expected is an error,
    // not a silently empty section on a page.
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static T Read<T>(IHostEnvironment environment, string name, string language)
    {
        ArgumentNullException.ThrowIfNull(environment);
        var path = Path.Combine(environment.ContentRootPath, DirectoryName, $"{name}.{language}.json");

        try
        {
            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(stream, _json)
                ?? throw new JsonException("The file contains null.");
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            throw new InvalidOperationException($"Content file {path} could not be read: {ex.Message}", ex);
        }
    }
}
