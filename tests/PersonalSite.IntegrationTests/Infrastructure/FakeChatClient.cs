using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace PersonalSite.IntegrationTests.Infrastructure;

/// <summary>
/// The outside model's place in the running app: answers in three pieces with a fixed bill. What it should say to which
/// question is <see cref="Reply"/>, so tests that run at the same time don't get in each other's way.
/// </summary>
public sealed class FakeChatClient : IChatClient
{
    public const string Model = "fake-model";
    public const int InputTokens = 1200;
    public const int OutputTokens = 34;

    /// <summary>Questions that contain this word are answered with <c>NO_ANSWER</c>.</summary>
    public const string UnknownTopic = "weather";

    /// <summary>Questions that contain this word stop after the first piece until <see cref="GoOn"/> is released.</summary>
    public const string InSlowMotion = "slowly";

    public SemaphoreSlim GoOn { get; } = new(0);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var prompt = messages.Last().Text;
        var question = prompt[prompt.LastIndexOf("Question:", StringComparison.Ordinal)..];
        foreach (var piece in Reply(question))
        {
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, piece) { ModelId = Model };
            if (question.Contains(InSlowMotion, StringComparison.Ordinal))
            {
                await GoOn.WaitAsync(cancellationToken);
            }
        }

        yield return new ChatResponseUpdate(
            ChatRole.Assistant,
            [new UsageContent(new UsageDetails { InputTokenCount = InputTokens, OutputTokenCount = OutputTokens })]);
    }

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The assistant streams.");

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() => GoOn.Dispose();

    private static string[] Reply(string question) =>
        question.Contains(UnknownTopic, StringComparison.Ordinal)
            ? ["NO_", "ANSWER"]
            : ["Mahdi studied ", "electrical engineering", " [1]."];
}
