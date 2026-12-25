using PersonalSite.Application.Search;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Search;

namespace PersonalSite.UnitTests.Search;

public sealed class ContentChunkerTests
{
    [Fact]
    public void Split_ShortSections_GivesOnePassageEachWithItsHeadingAndLink()
    {
        var document = Document(
            new ContentSection(Heading: null, Anchor: null, "A system for a gym."),
            new ContentSection("The problem", "the-problem", "Lockers were given out by hand."));

        ContentChunker.Split(document).ShouldBe(
        [
            new ContentPassage("Gym", null, "/projects/gym", "A system for a gym."),
            new ContentPassage("Gym", "The problem", "/projects/gym#the-problem", "Lockers were given out by hand."),
        ]);
    }

    [Fact]
    public void Split_LongSection_CutsBetweenLinesAndKeepsEverything()
    {
        var lines = Enumerable.Range(1, 12).Select(i => $"{i}. {new string('x', 90)}").ToList();

        var texts = Split(string.Join('\n', lines));

        texts.Count.ShouldBeGreaterThan(1);
        texts.ShouldAllBe(text => text.Length <= ContentChunker.MaxLength);
        texts.SelectMany(text => text.Split('\n')).ShouldBe(lines);
    }

    [Theory]
    [InlineData("This sentence is here to fill the paragraph. ")]
    [InlineData("آیا این جمله فقط پاراگراف را پر می‌کند؟ ")]
    public void Split_LongParagraph_CutsAfterASentence(string sentence)
    {
        var paragraph = string.Concat(Enumerable.Repeat(sentence, 30)).Trim();

        var texts = Split(paragraph);

        texts.Count.ShouldBeGreaterThan(1);
        texts.ShouldAllBe(text => text.Length <= ContentChunker.MaxLength && text.EndsWith(sentence.Trim(), StringComparison.Ordinal));
        string.Join(' ', texts).ShouldBe(paragraph);
    }

    [Fact]
    public void Split_LongTextWithoutSentences_CutsBetweenWords()
    {
        var words = string.Join(' ', Enumerable.Range(1000, 300));

        var texts = Split(words);

        texts.ShouldAllBe(text => text.Length <= ContentChunker.MaxLength);
        string.Join(' ', texts).ShouldBe(words);
    }

    [Fact]
    public void Split_TextWithoutAnyBreak_StillCutsIt()
    {
        var texts = Split(new string('x', 1234));

        texts.ShouldAllBe(text => text.Length <= ContentChunker.MaxLength);
        texts.Sum(text => text.Count(character => character == 'x')).ShouldBe(1234);
    }

    [Fact]
    public void Split_BlankSection_GivesNothing() => Split(" \n ").ShouldBeEmpty();

    [Fact]
    public void EmbeddingInput_NamesWhatTheTextIsAbout()
    {
        new ContentPassage("Gym", "The problem", "/projects/gym", "By hand.").EmbeddingInput.ShouldBe("Gym › The problem\nBy hand.");
        new ContentPassage("Gym", null, "/projects/gym", "By hand.").EmbeddingInput.ShouldBe("Gym\nBy hand.");
    }

    [Fact]
    public void InputHash_ChangesWithTheTextAndTheModelButNotWithTheAddress()
    {
        var passage = new ContentPassage("Gym", null, "/projects/gym", "By hand.");

        var hash = passage.InputHash("model-a");

        hash.Length.ShouldBe(ContentChunk.InputHashLength);
        (passage with { Path = "/projects/gym-system" }).InputHash("model-a").ShouldBe(hash);
        (passage with { Text = "By machine." }).InputHash("model-a").ShouldNotBe(hash);
        passage.InputHash("model-b").ShouldNotBe(hash);
    }

    private static List<string> Split(string text) =>
        [.. ContentChunker.Split(Document(new ContentSection(null, null, text))).Select(passage => passage.Text)];

    private static ContentDocument Document(params ContentSection[] sections) =>
        new(ContentOwnerType.Project, "1", Language.En, "Gym", "/projects/gym", sections);
}
