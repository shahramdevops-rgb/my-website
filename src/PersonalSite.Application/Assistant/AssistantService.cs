using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using PersonalSite.Application.Common.Embeddings;
using PersonalSite.Application.Common.Results;
using PersonalSite.Application.Features;
using PersonalSite.Application.Search;
using PersonalSite.Application.Site;
using PersonalSite.Domain.Common;

namespace PersonalSite.Application.Assistant;

/// <summary>
/// The public assistant (P12-T8, ADR-030), a RAG: we search the site's own text for the question (retrieval), and an
/// outside model writes an answer from what was found (generation), with the numbers of its sources. One question, one
/// answer: nothing is remembered, stored or logged of either.
/// </summary>
public sealed partial class AssistantService(
    IVariantFeatureManager features,
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    IContentVectorSearch search,
    IAssistantBudget budget,
    IChatClient chat,
    IOptions<AssistantOptions> options,
    IOptions<SiteOptions> site,
    TimeProvider clock,
    ILogger<AssistantService> logger)
{
    public const int QuestionMaxLength = 300;

    /// <summary>
    /// Measured on 2026-12-25 with 34 real questions per language: the right passage is among the first five for 32
    /// (English) and 29 (Persian), among the first eight for 34 and 31. A word search beside the vectors (hybrid) found
    /// no more than that, in Persian less, so there is none.
    /// </summary>
    public const int PassagesPerAnswer = 8;

    /// <summary>
    /// Looks the question up and starts the answer. What can be refused is refused here, while an HTTP status can still
    /// say so; from the first event on the status is a 200 and trouble is an <see cref="AssistantFailed"/>.
    /// </summary>
    public async Task<Result<AssistantAnswer>> AskAsync(AssistantQuestion asked, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(asked);

        if (!await features.IsEnabledAsync(FeatureFlags.AiChat, ct))
        {
            return AssistantErrors.Disabled;
        }

        // On one line, so that a question can't look like one more passage in the prompt. JSON can say null all the same.
        var question = string.Join(' ', (asked.Question ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (question.Length == 0)
        {
            return AssistantErrors.QuestionRequired;
        }

        if (question.Length > QuestionMaxLength)
        {
            return AssistantErrors.QuestionTooLong;
        }

        var start = clock.GetTimestamp();
        var vector = await embeddings.EmbedQuestionAsync(question, ct);
        var embeddingMs = MillisecondsSince(start);

        start = clock.GetTimestamp();
        var matches = await search.FindNearestAsync(vector, asked.Language, PassagesPerAnswer, ct);
        var facts = new AssistantFacts(embeddingMs, MillisecondsSince(start), null, null, null, null, null);

        IReadOnlyList<AssistantPassage> passages =
        [
            .. matches.Select((match, index) => new AssistantPassage(
                index + 1, match.Title, match.Heading, match.Path, match.Text, Math.Round(match.Similarity, 3))),
        ];
        return new AssistantAnswer(AnswerAsync(asked.Language, question, passages, facts, ct));
    }

    private async IAsyncEnumerable<AssistantEvent> AnswerAsync(
        Language language,
        string question,
        IReadOnlyList<AssistantPassage> passages,
        AssistantFacts facts,
        [EnumeratorCancellation] CancellationToken ct)
    {
        yield return new AssistantPassages(passages);

        // Only while the index is empty (right after the flag was switched on). The model could say nothing else.
        if (passages.Count == 0)
        {
            yield return new AssistantDone(AssistantOutcome.NotFound, [], facts);
            yield break;
        }

        var limits = options.Value;
        var owner = language == Language.Fa ? site.Value.Name.Fa : site.Value.Name.En;
        var messages = AssistantPrompt.Create(owner, language, passages, question);

        var day = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var reserved = AssistantPrompt.EstimateTokens(messages) + limits.MaxAnswerTokens;
        if (!await budget.TryReserveAsync(day, reserved, limits.DailyTokenBudget, ct))
        {
            LogBudgetSpent(limits.DailyTokenBudget);
            yield return new AssistantFailed(AssistantFailure.BudgetSpent);
            yield break;
        }

        // Stays null when nobody can say what it cost (the visitor left, the connection broke): then the reservation stays.
        long? used = null;
        try
        {
            using var timeout = new CancellationTokenSource(limits.Timeout, clock);
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token);

            var reply = new ModelReply();
            var usage = new UsageDetails();
            var model = chat.GetService<ChatClientMetadata>()?.DefaultModelId;
            var hasStarted = false;
            var hasLeft = false;
            int? firstTextMs = null;
            var start = clock.GetTimestamp();

            await using var updates = chat
                .GetStreamingResponseAsync(messages, new ChatOptions { MaxOutputTokens = limits.MaxAnswerTokens }, stop.Token)
                .GetAsyncEnumerator(stop.Token);
            while (true)
            {
                try
                {
                    if (!await updates.MoveNextAsync())
                    {
                        break;
                    }
                }
                // The visitor pressed stop or closed the page. That is no error: thrown on, it would be logged as one.
                catch (Exception) when (ct.IsCancellationRequested)
                {
                    LogVisitorLeft(MillisecondsSince(start));
                    hasLeft = true;
                    break;
                }
                // Whatever else the provider's client throws (refused, 401, 429, a broken line, our own timeout): the visitor
                // gets the same message.
                catch (Exception exception)
                {
                    LogModelFailed(exception, MillisecondsSince(start));

                    // Turned away at the door costs nothing. Otherwise an hour of outage would eat the day's budget.
                    used = hasStarted || timeout.IsCancellationRequested ? null : 0;
                    reply = null;
                    break;
                }

                hasStarted = true;
                var update = updates.Current;
                model = update.ModelId ?? model;
                foreach (var reported in update.Contents.OfType<UsageContent>())
                {
                    usage.Add(reported.Details);
                }

                var text = reply.Add(update.Text);
                if (text.Length > 0)
                {
                    firstTextMs ??= MillisecondsSince(start);
                    yield return new AssistantText(text);
                }
            }

            if (hasLeft)
            {
                yield break;
            }

            if (reply is null)
            {
                yield return new AssistantFailed(AssistantFailure.Unavailable);
                yield break;
            }

            if (usage.InputTokenCount is not null || usage.OutputTokenCount is not null)
            {
                used = (usage.InputTokenCount ?? 0) + (usage.OutputTokenCount ?? 0);
            }

            var rest = reply.Complete();
            if (rest.Length > 0)
            {
                firstTextMs ??= MillisecondsSince(start);
                yield return new AssistantText(rest);
            }

            if (reply.IsEmpty)
            {
                LogEmptyAnswer(model);
                yield return new AssistantFailed(AssistantFailure.Unavailable);
                yield break;
            }

            facts = facts with
            {
                Model = model,
                FirstTextMs = firstTextMs,
                ModelMs = MillisecondsSince(start),
                InputTokens = usage.InputTokenCount,
                OutputTokens = usage.OutputTokenCount,
            };
            var outcome = reply.IsNoAnswer ? AssistantOutcome.NotFound : AssistantOutcome.Answered;
            LogAnswered(outcome, language, facts.ModelMs, facts.InputTokens, facts.OutputTokens);
            yield return new AssistantDone(outcome, reply.CitedPassages(passages.Count), facts);
        }
        finally
        {
            if (used is { } tokens)
            {
                // Not with ct: also when the visitor closes the page on the last word, what it cost has to be written down.
                await budget.SettleAsync(day, reserved, tokens, CancellationToken.None);
            }
        }
    }

    private int MillisecondsSince(long start) => (int)Math.Round(clock.GetElapsedTime(start).TotalMilliseconds);

    // Never the question or the answer: people write private things into a chat (rules.md §10).
    [LoggerMessage(LogLevel.Information, "Assistant: {Outcome} in {Language}, model {ModelMs} ms, {InputTokens} + {OutputTokens} tokens")]
    private partial void LogAnswered(AssistantOutcome outcome, Language language, int? modelMs, long? inputTokens, long? outputTokens);

    [LoggerMessage(LogLevel.Information, "Assistant: the visitor left after {Elapsed} ms")]
    private partial void LogVisitorLeft(int elapsed);

    [LoggerMessage(LogLevel.Warning, "Assistant: today's budget of {Budget} tokens is spent")]
    private partial void LogBudgetSpent(long budget);

    [LoggerMessage(LogLevel.Warning, "Assistant: the model failed after {Elapsed} ms")]
    private partial void LogModelFailed(Exception exception, int elapsed);

    [LoggerMessage(LogLevel.Warning, "Assistant: {Model} answered without any text")]
    private partial void LogEmptyAnswer(string? model);
}
