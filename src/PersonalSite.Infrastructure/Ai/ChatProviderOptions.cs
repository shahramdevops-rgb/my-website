using System.Diagnostics.CodeAnalysis;

namespace PersonalSite.Infrastructure.Ai;

/// <summary>
/// Section <c>Ai:Chat</c>: the outside service that writes the answers (ADR-015, ADR-030), any that speaks OpenAI's API.
/// Changing it is a change of these three values. All or none; without them <c>Ai.Chat</c> can't be switched on.
/// </summary>
public sealed class ChatProviderOptions
{
    public const string SectionName = "Ai:Chat";

    /// <summary>The API's base address with its version, e.g. <c>https://api.example.com/v1</c>.</summary>
    public Uri? Endpoint { get; set; }

    /// <summary>A secret: only from the environment (.env, user-secrets).</summary>
    public string? ApiKey { get; set; }

    public string? Model { get; set; }

    [MemberNotNullWhen(true, nameof(Endpoint), nameof(ApiKey), nameof(Model))]
    public bool IsConfigured => Endpoint is not null && !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(Model);

    /// <summary>https, because the key travels with every question; plain http only to this machine (a stand-in, in development).</summary>
    public bool IsValid() => IsConfigured
        ? Endpoint is { IsAbsoluteUri: true, Scheme: "https" } or { IsAbsoluteUri: true, Scheme: "http", IsLoopback: true }
        : Endpoint is null && string.IsNullOrWhiteSpace(ApiKey) && string.IsNullOrWhiteSpace(Model);
}
