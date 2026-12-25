using PersonalSite.Application.Assistant;

namespace PersonalSite.UnitTests.Assistant;

public sealed class ModelReplyTests
{
    [Fact]
    public void Add_OrdinaryAnswer_ShowsEveryPieceAtOnce()
    {
        var reply = new ModelReply();

        Show(reply, "Mahdi ", "builds ", "APIs [1].").ShouldBe(["Mahdi ", "builds ", "APIs [1]."]);
        reply.IsNoAnswer.ShouldBeFalse();
    }

    // However the provider cuts it, no piece of the code word may reach the page.
    [Theory]
    [InlineData("NO_ANSWER")]
    [InlineData("N", "O_ANS", "WER")]
    [InlineData("\n", "NO", "_", "ANSWER", ".")]
    [InlineData("NO_ANSWER", " The passages say nothing about it.")]
    public void Add_NoAnswer_ShowsNothing(params string[] pieces)
    {
        var reply = new ModelReply();

        Show(reply, pieces).ShouldBeEmpty();
        reply.IsNoAnswer.ShouldBeTrue();
    }

    [Theory]
    [InlineData(new[] { "NO", " he doesn't." }, new[] { "NO he doesn't." })]
    [InlineData(new[] { "NO" }, new[] { "NO" })]
    [InlineData(new[] { "  ", "Yes" }, new[] { "Yes" })]
    public void Add_StartsLikeTheCodeWord_IsShownOnceItIsClear(string[] pieces, string[] shown)
    {
        var reply = new ModelReply();

        Show(reply, pieces).ShouldBe(shown);
        reply.IsNoAnswer.ShouldBeFalse();
    }

    [Theory]
    [InlineData]
    [InlineData("")]
    [InlineData(" ", "\n")]
    public void IsEmpty_NoText_IsTrue(params string[] pieces)
    {
        var reply = new ModelReply();

        Show(reply, pieces).ShouldBeEmpty();
        reply.IsEmpty.ShouldBeTrue();
    }

    [Theory]
    [InlineData("First [2]. Then [1], again [2].", new[] { 2, 1 })]
    [InlineData("Both [1, 3].", new[] { 1, 3 })]
    [InlineData("هر دو [۲] و [۱، ۳].", new[] { 2, 1, 3 })]
    [InlineData("Made up [9] and [0].", new int[0])]
    [InlineData("An array[i] and [2024] are none.", new int[0])]
    public void CitedPassages_Text_AreTheNumbersWithAPassage(string text, int[] cited)
    {
        var reply = new ModelReply();
        reply.Add(text);

        reply.CitedPassages(passageCount: 3).ShouldBe(cited);
    }

    // A number cut in two by the stream still counts.
    [Fact]
    public void CitedPassages_NumberInTwoPieces_IsFound()
    {
        var reply = new ModelReply();
        Show(reply, "So it is [", "2", "].");

        reply.CitedPassages(passageCount: 3).ShouldBe([2]);
    }

    private static List<string> Show(ModelReply reply, params string[] pieces)
    {
        List<string> shown = [];
        foreach (var piece in pieces)
        {
            shown.Add(reply.Add(piece));
        }

        shown.Add(reply.Complete());
        return [.. shown.Where(text => text.Length > 0)];
    }
}
