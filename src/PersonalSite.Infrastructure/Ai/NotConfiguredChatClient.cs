using Microsoft.Extensions.AI;

namespace PersonalSite.Infrastructure.Ai;

/// <summary>
/// Stands in while no provider is configured, so that everything that needs an <see cref="IChatClient"/> can still be
/// created. Nothing calls it: the API doesn't start with <c>Ai.Chat</c> on and no provider.
/// </summary>
internal sealed class NotConfiguredChatClient : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) => throw NotConfigured();

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) => throw NotConfigured();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }

    private static InvalidOperationException NotConfigured() => new($"{ChatProviderOptions.SectionName} is not set: there is no model to ask.");
}
