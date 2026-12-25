using PersonalSite.Infrastructure.Ai;

namespace PersonalSite.UnitTests.Ai;

/// <summary>
/// The expected ids come from the model's original tokenizer (Hugging Face <c>tokenizers</c> 0.x with the
/// <c>tokenizer.json</c> of intfloat/multilingual-e5-small). A wrong id is not an error anywhere, it only makes the
/// vectors worse, so it has to be caught here.
/// </summary>
public sealed class E5TokenizerTests
{
    private static readonly E5Tokenizer _tokenizer =
        E5Tokenizer.Load(Path.Combine(EmbeddingModelFixture.ModelPath, OnnxEmbeddingGenerator.TokenizerFile));

    [Theory]
    [InlineData("query: سلام دنیا", new long[] { 0, 41, 1294, 12, 15544, 8640, 2 })]
    [InlineData("می‌خواهم یک چت‌بات بسازم", new long[] { 0, 383, 140113, 1616, 8071, 368, 7635, 157840, 14733, 2 })]
    [InlineData("passage: C#/.NET 10 — ۷۲ کمد", new long[] { 0, 46692, 12, 313, 4904, 64, 5, 17777, 209, 292, 35787, 28709, 5435, 826, 2 })]
    [InlineData("كتاب ي عربي", new long[] { 0, 30475, 767, 79688, 2 })]
    [InlineData("naïve café 😀", new long[] { 0, 24, 9392, 272, 26216, 21119, 2 })]
    [InlineData("  two  spaces\nand newline ", new long[] { 0, 6626, 32628, 7, 136, 3525, 2256, 2 })]
    public void Encode_Text_GivesTheOriginalTokenizersIds(string text, long[] expected)
    {
        var ids = _tokenizer.Encode(text, out var truncated);

        ids.ShouldBe(expected);
        truncated.ShouldBeFalse();
    }

    [Fact]
    public void Encode_UnknownCharacter_GivesTheUnknownId()
    {
        // A letter of the Shavian alphabet, which the model never saw.
        var ids = _tokenizer.Encode("𐑐", out _);

        ids.ShouldContain(3);
    }

    [Fact]
    public void Encode_TooLong_KeepsTheBeginningAndTheEndMark()
    {
        var text = string.Join(' ', Enumerable.Repeat("سلام", 1000));

        var ids = _tokenizer.Encode(text, out var truncated);

        truncated.ShouldBeTrue();
        ids.Length.ShouldBe(E5Tokenizer.MaxTokens);
        ids[^1].ShouldBe(2);
    }
}
