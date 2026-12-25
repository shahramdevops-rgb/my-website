namespace PersonalSite.Application.Assistant;

/// <summary>Section <c>Ai:Assistant</c>: what the public assistant may use (ADR-030).</summary>
public sealed class AssistantOptions
{
    public const string SectionName = "Ai:Assistant";

    /// <summary>
    /// Tokens per day (UTC), in and out together, over all visitors; with the model's price, the most a day can cost.
    /// An answer takes about 2,000, so the default is around a hundred questions.
    /// </summary>
    public long DailyTokenBudget { get; set; } = 200_000;

    /// <summary>The longest answer the model may write, in tokens.</summary>
    public int MaxAnswerTokens { get; set; } = 600;

    /// <summary>For one whole answer, from the call of the model to its last word.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(45);
}
