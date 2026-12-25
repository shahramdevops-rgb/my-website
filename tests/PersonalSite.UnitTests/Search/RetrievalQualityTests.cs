using System.Text.Json;
using PersonalSite.Application.Assistant;
using PersonalSite.Application.Common.Embeddings;
using PersonalSite.Application.Search;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Search;
using PersonalSite.UnitTests.Ai;
using Xunit.Sdk;

namespace PersonalSite.UnitTests.Search;

/// <summary>
/// Does the search find the right passage? Real questions (<c>questions.json</c>) on the real text of the site with the
/// real model: the only test that notices when a change to the texts, the cutting or the model makes answers worse.
/// </summary>
public sealed class RetrievalQualityTests(EmbeddingModelFixture model, ITestOutputHelper output) : IClassFixture<EmbeddingModelFixture>
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    // An answer is written from several passages, so it is enough that the right one is among those the model gets.
    // Measured on 2026-12-25: all 35 in English, 32 in Persian. A little below, so that editing a page doesn't break the
    // build; if it does fail, read the list of misses before changing a number. None of the examples the assistant offers
    // (assistant.examples in the front-end's messages) may be missed: whoever clicks one must get an answer.
    [Theory]
    [InlineData(Language.En, 32)]
    [InlineData(Language.Fa, 29)]
    public async Task Search_RealQuestions_FindsTheRightPassageForTheAnswer(Language language, int minimum)
    {
        var ct = TestContext.Current.CancellationToken;
        var code = language.ToString().ToLowerInvariant();
        var passages = Passages(Read<SiteTextFile>("src", "PersonalSite.Api", "Content", $"site-text.{code}.json"), language);
        var vectors = await model.Generator.EmbedPassagesAsync([.. passages.Select(item => item.Passage.EmbeddingInput)], ct);
        var questions = Read<IReadOnlyList<Question>>("tests", "PersonalSite.UnitTests", "Search", "questions.json");

        var found = 0;
        var missedExamples = new List<string>();
        foreach (var question in questions)
        {
            var text = language == Language.Fa ? question.Fa : question.En;
            var asked = (await model.Generator.EmbedQuestionAsync(text, ct)).ToArray();
            var nearest = passages
                .Zip(vectors, (item, vector) => (item.Source, Score: vector.ToArray().Zip(asked, (x, y) => x * y).Sum()))
                .OrderByDescending(item => item.Score)
                .Take(AssistantService.PassagesPerAnswer)
                .Select(item => item.Source)
                .ToList();

            if (nearest.Intersect(question.Sources).Any())
            {
                found++;
            }
            else
            {
                if (question.IsExample)
                {
                    missedExamples.Add(text);
                }

                output.WriteLine($"missed: {text} (expected {string.Join(" or ", question.Sources)}, got {string.Join(", ", nearest)})");
            }
        }

        output.WriteLine($"{code}: {found} of {questions.Count}, {passages.Count} passages");
        missedExamples.ShouldBeEmpty();
        found.ShouldBeGreaterThanOrEqualTo(minimum);
    }

    /// <summary>Every section cut on its own, so that each passage knows its section: <c>/about#2</c>, counted from 0.</summary>
    private static List<(string Source, ContentPassage Passage)> Passages(SiteTextFile file, Language language) =>
    [
        .. from page in file.Pages
           from section in page.Sections.Select((section, index) => (Source: $"{page.Path}#{index}", section.Heading, section.Text))
           from passage in ContentChunker.Split(new ContentDocument(
               ContentOwnerType.Page, page.Path, language, page.Title, page.Path, [new ContentSection(section.Heading, null, section.Text)]))
           select (section.Source, passage),
    ];

    private static T Read<T>(params string[] path) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine([EmbeddingModelFixture.RepositoryRoot, .. path])), _json)
        ?? throw new XunitException($"{path[^1]} is empty.");

    private sealed record SiteTextFile(IReadOnlyList<SiteTextPage> Pages);

    private sealed record Question(string En, string Fa, IReadOnlyList<string> Sources, bool IsExample = false);
}
