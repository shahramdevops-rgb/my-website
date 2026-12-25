using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;

namespace PersonalSite.Infrastructure.Ai;

/// <summary>
/// The one place that knows the provider's client library. Everything else sees an <see cref="IChatClient"/>, so another
/// kind of provider means another factory and nothing else.
/// </summary>
internal static class OpenAiChatClientFactory
{
    // The library's default is three. A visitor is waiting, and every retry waits longer: one for a hiccup, then say so.
    private const int _maxRetries = 1;

    public static IChatClient Create(ChatProviderOptions provider)
    {
        // The flag Ai.Chat is off then (checked at start).
        if (!provider.IsConfigured)
        {
            return new NotConfiguredChatClient();
        }

        // No timeout here: the library's own only covers silence, AssistantOptions.Timeout the whole answer.
        var options = new OpenAIClientOptions
        {
            Endpoint = provider.Endpoint,
            RetryPolicy = new ClientRetryPolicy(_maxRetries),
        };
        return new ChatClient(provider.Model, new ApiKeyCredential(provider.ApiKey), options).AsIChatClient();
    }
}
