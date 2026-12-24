using Microsoft.Extensions.AI;
using PersonalSite.Application.Common.Embeddings;

namespace PersonalSite.UnitTests.Ai;

public sealed class OnnxEmbeddingGeneratorTests(EmbeddingModelFixture model) : IClassFixture<EmbeddingModelFixture>
{
    private static readonly string[] _passages =
    [
        "بهینه‌سازی کارایی و پایگاه داده: صفحه‌های کند، تایم‌اوت‌ها، پایگاه داده‌ای که زیر بار کم می‌آورد.",
        "تحویل: استقرار، مستندات و کد منبع در مخزن خودتان.",
        "یک API برای رزرو صندلی سینما: فیلم‌ها، سانس‌ها، رزروها و نظرها.",
    ];

    [Theory]
    [InlineData("هوا امروز خیلی سرد است", "امروز سرمای شدیدی داریم", "قیمت دلار افزایش یافت")]
    [InlineData("چطور رمز عبورم را عوض کنم؟", "روش تغییر گذرواژه چیست؟", "بهترین رستوران شهر کجاست؟")]
    [InlineData("قطار دیر به ایستگاه رسید", "ترن با تأخیر وارد ایستگاه شد", "گربه روی مبل خوابیده است")]
    [InlineData("چطور رمز عبورم را عوض کنم؟", "How do I change my password?", "The cat is asleep on the sofa")]
    public async Task EmbedQuestion_SameMeaningInOtherWords_IsCloserThanUnrelated(string text, string sameMeaning, string unrelated)
    {
        var vector = await EmbedAsync(text);

        Similarity(vector, await EmbedAsync(sameMeaning))
            .ShouldBeGreaterThan(Similarity(vector, await EmbedAsync(unrelated)));
    }

    [Theory]
    [InlineData("چرا پایگاه دادهٔ من کند است؟", 0)]
    [InlineData("کد پروژه را هم تحویل می‌دهی؟", 1)]
    [InlineData("خرید بلیت فیلم", 2)]
    [InlineData("How can I make a slow database faster?", 0)]
    public async Task EmbedQuestion_AgainstPassages_FindsTheOneThatAnswers(string question, int expected)
    {
        var passages = await model.Generator.EmbedPassagesAsync(_passages, TestContext.Current.CancellationToken);

        var vector = await EmbedAsync(question);

        var scores = passages.Select(passage => Similarity(vector, passage)).ToList();
        scores.IndexOf(scores.Max()).ShouldBe(expected);
    }

    [Fact]
    public async Task EmbedPassages_Several_ReturnsOneVectorOfLengthOneEach_InTheirOrder()
    {
        var ct = TestContext.Current.CancellationToken;

        var together = await model.Generator.EmbedPassagesAsync(_passages, ct);

        together.Count.ShouldBe(_passages.Length);
        for (var i = 0; i < _passages.Length; i++)
        {
            together[i].Length.ShouldBe(384);
            Similarity(together[i], together[i]).ShouldBe(1f, 0.0001f);
            var alone = await model.Generator.EmbedPassagesAsync([_passages[i]], ct);
            alone[0].ToArray().ShouldBe(together[i].ToArray());
        }
    }

    [Fact]
    public async Task EmbedQuestion_ManyAtOnce_GivesTheSameVectors()
    {
        var expected = await EmbedAsync(_passages[0]);

        var parallel = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => EmbedAsync(_passages[0]))));

        parallel.ShouldAllBe(vector => vector.ToArray().SequenceEqual(expected.ToArray()));
    }

    [Fact]
    public async Task Generate_TextLongerThanTheModelReads_EmbedsTheBeginning()
    {
        var text = string.Join(' ', Enumerable.Repeat(_passages[0], 60));

        var embeddings = await model.Generator.GenerateAsync(
            [text], PurposeOptions(EmbeddingPurpose.Passage), TestContext.Current.CancellationToken);

        embeddings.Usage!.InputTokenCount.ShouldBe(512);
        embeddings[0].Vector.Length.ShouldBe(384);
    }

    [Fact]
    public async Task Generate_WithoutPurpose_Throws() =>
        await Should.ThrowAsync<ArgumentException>(
            () => model.Generator.GenerateAsync(["سلام"], cancellationToken: TestContext.Current.CancellationToken));

    [Theory]
    [InlineData("")]
    [InlineData("  \n")]
    public async Task EmbedQuestion_Blank_Throws(string text) =>
        await Should.ThrowAsync<ArgumentException>(() => EmbedAsync(text));

    [Fact]
    public async Task EmbedQuestion_ModelFilesMissing_SaysHowToFetchThem()
    {
        using var generator = EmbeddingModelFixture.Create(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

        var exception = await Should.ThrowAsync<FileNotFoundException>(
            () => generator.EmbedQuestionAsync("سلام", TestContext.Current.CancellationToken));

        exception.Message.ShouldContain("dotnet msbuild models/embedding-model.proj");
    }

    [Fact]
    public void GetService_Metadata_NamesModelAndDimensions()
    {
        var metadata = ((IEmbeddingGenerator)model.Generator).GetService<EmbeddingGeneratorMetadata>();

        metadata.ShouldNotBeNull();
        metadata.DefaultModelId.ShouldBe("multilingual-e5-small");
        metadata.DefaultModelDimensions.ShouldBe(384);
    }

    private Task<ReadOnlyMemory<float>> EmbedAsync(string text) =>
        model.Generator.EmbedQuestionAsync(text, TestContext.Current.CancellationToken);

    private static EmbeddingGenerationOptions PurposeOptions(EmbeddingPurpose purpose) =>
        new() { AdditionalProperties = new() { [EmbeddingPurposeExtensions.PurposeProperty] = purpose } };

    // The cosine similarity, because the vectors have length 1.
    private static float Similarity(ReadOnlyMemory<float> a, ReadOnlyMemory<float> b) =>
        a.ToArray().Zip(b.ToArray(), (x, y) => x * y).Sum();
}
