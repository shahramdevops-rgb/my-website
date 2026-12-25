using System.Text.Json.Serialization;
using PersonalSite.Domain.Common;

namespace PersonalSite.Application.Assistant;

/// <summary>What a visitor asks. The answer is looked up and written in <paramref name="Language"/>.</summary>
public sealed record AssistantQuestion(Language Language, string Question);

/// <summary>An answer that is still being written: its parts, in order, as they come.</summary>
public sealed record AssistantAnswer(IAsyncEnumerable<AssistantEvent> Events);

/// <summary>
/// One part of an answer. The order is always: <see cref="AssistantPassages"/> once, <see cref="AssistantText"/> any number
/// of times, then exactly one of <see cref="AssistantDone"/> and <see cref="AssistantFailed"/>. A stream that ends without
/// either was cut off on the way.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(AssistantPassages), "passages")]
[JsonDerivedType(typeof(AssistantText), "text")]
[JsonDerivedType(typeof(AssistantDone), "done")]
[JsonDerivedType(typeof(AssistantFailed), "failed")]
public abstract record AssistantEvent;

/// <summary>What the search found and the model gets to read, best first. Sent at once, before the model is asked.</summary>
public sealed record AssistantPassages(IReadOnlyList<AssistantPassage> Passages) : AssistantEvent;

/// <summary>
/// A piece of the site's text. The answer refers to it as <c>[<paramref name="Number"/>]</c>, counted from 1.
/// <paramref name="Path"/> is the address without the language. <paramref name="Similarity"/> only says something in
/// comparison with the others: this model gives unrelated texts about 0.8 too.
/// </summary>
public sealed record AssistantPassage(int Number, string Title, string? Heading, string Path, string Text, double Similarity);

/// <summary>The next piece of the answer, to be put behind the ones before. Plain text, no Markdown.</summary>
public sealed record AssistantText(string Text) : AssistantEvent;

/// <summary>The answer is complete. <paramref name="Cited"/>: the numbers of the passages it refers to, in order of appearance.</summary>
public sealed record AssistantDone(AssistantOutcome Outcome, IReadOnlyList<int> Cited, AssistantFacts Facts) : AssistantEvent;

/// <summary>There is no (complete) answer. The passages sent before are still worth showing.</summary>
public sealed record AssistantFailed(AssistantFailure Reason) : AssistantEvent;

public enum AssistantOutcome
{
    Answered,

    /// <summary>The site says nothing about it. No text was sent; what the visitor reads instead is the front-end's.</summary>
    NotFound,
}

public enum AssistantFailure
{
    /// <summary>The day's tokens are used up; tomorrow (UTC) it works again.</summary>
    BudgetSpent,

    /// <summary>The model didn't answer, not in time, or stopped in the middle.</summary>
    Unavailable,
}

/// <summary>
/// How the answer came about, all of it measured (ADR-018): milliseconds per step, <paramref name="FirstTextMs"/> and
/// <paramref name="ModelMs"/> counted from the call of the model. The last five are null when the model wasn't asked;
/// the token counts also when the provider didn't report them.
/// </summary>
public sealed record AssistantFacts(
    int EmbeddingMs,
    int SearchMs,
    string? Model,
    int? FirstTextMs,
    int? ModelMs,
    long? InputTokens,
    long? OutputTokens);
