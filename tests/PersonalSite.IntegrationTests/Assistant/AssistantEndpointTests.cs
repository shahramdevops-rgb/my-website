using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Api.Configuration;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Search;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Assistant;

/// <summary>
/// <c>POST /api/assistant/messages</c> in the running app: real index, real embedding model, real budget; only the outside
/// model is a stand-in (<see cref="FakeChatClient"/>).
/// </summary>
public sealed class AssistantEndpointTests(WebAppFactory factory)
{
    private const string _path = Routes.Api + Routes.Assistant + Routes.Messages;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("en", "Where did you study?")]
    [InlineData("fa", "کجا درس خوانده‌ای؟")]
    public async Task Ask_QuestionTheSiteAnswers_StreamsTheRightPassagesAndTheAnswer(string language, string question)
    {
        await WaitForTheIndexAsync();

        var response = await AskAsync(new { language, question });

        response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        response.ContentType.ShouldBe("text/event-stream");
        // A proxy that compresses or caches would hold the pieces back until the answer is complete.
        response.Headers.CacheControl.ToString().ShouldContain("no-cache");
        response.Headers.CacheControl.ToString().ShouldContain("no-transform");
        response.Headers.ContentEncoding.ToString().ShouldBe("identity");
        var events = await ReadEventsAsync(response);
        events.Select(part => part.GetProperty("type").GetString()).ShouldBe(["passages", "text", "text", "text", "done"]);

        var passages = events[0].GetProperty("passages").EnumerateArray().ToList();
        passages.Count.ShouldBe(8);
        passages.Select(passage => passage.GetProperty("number").GetInt32()).ShouldBe(Enumerable.Range(1, 8));
        passages.Select(passage => passage.GetProperty("path").GetString()).ShouldContain(path => path == "/resume" || path == "/about");
        string.Concat(events[1..4].Select(part => part.GetProperty("text").GetString())).ShouldBe("Mahdi studied electrical engineering [1].");

        var done = events[4];
        done.GetProperty("outcome").GetString().ShouldBe("answered");
        done.GetProperty("cited").EnumerateArray().Select(number => number.GetInt32()).ShouldBe([1]);
        var facts = done.GetProperty("facts");
        facts.GetProperty("model").GetString().ShouldBe(FakeChatClient.Model);
        facts.GetProperty("inputTokens").GetInt32().ShouldBe(FakeChatClient.InputTokens);
        facts.GetProperty("outputTokens").GetInt32().ShouldBe(FakeChatClient.OutputTokens);
    }

    [Fact]
    public async Task Ask_ModelFindsNoAnswer_SaysSoWithoutText()
    {
        await WaitForTheIndexAsync();

        var events = await ReadEventsAsync(await AskAsync(new { language = "en", question = $"How is the {FakeChatClient.UnknownTopic}?" }));

        events.Select(part => part.GetProperty("type").GetString()).ShouldBe(["passages", "done"]);
        events[1].GetProperty("outcome").GetString().ShouldBe("notFound");
    }

    // Each piece has to leave the API when it is written, not when the answer is complete.
    [Fact]
    public async Task Ask_ModelStillWriting_FirstPieceIsAlreadyThere()
    {
        await WaitForTheIndexAsync();

        var response = await AskAsync(new { language = "en", question = $"Tell me {FakeChatClient.InSlowMotion} where you studied." });

        using var reader = new StreamReader(response.Body);
        (await ReadEventAsync(reader)).GetProperty("type").GetString().ShouldBe("passages");
        (await ReadEventAsync(reader)).GetProperty("text").GetString().ShouldBe("Mahdi studied ");
        factory.Chat.GoOn.Release(3);
        (await reader.ReadToEndAsync(Ct)).ShouldContain("\"type\":\"done\"");
    }

    [Fact]
    public async Task Ask_NoQuestion_Returns400WithTheField()
    {
        var response = await AskAsync(new { language = "en", question = (string?)null });

        response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        var problem = await response.ReadJsonAsync();
        problem.GetProperty("code").GetString().ShouldBe("assistant.invalid_question");
        problem.GetProperty("errors").GetProperty("question")[0].GetString().ShouldBe("required");
    }

    // Otherwise any page on the web could spend the budget through its visitors' browsers.
    [Fact]
    public async Task Ask_FromAnotherSite_Returns403()
    {
        var context = await factory.SendAsync(
            HttpMethods.Post, _path, new { language = "en", question = "Hi?" }, configure: request => request.Headers["Sec-Fetch-Site"] = "cross-site");

        context.Response.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task Ask_TooManyQuestions_Returns429()
    {
        var visitor = ApiRequests.NewClientAddress();
        for (var i = 0; i < RateLimiting.AssistantPermitLimit; i++)
        {
            // A question that is refused costs nothing and still counts.
            (await AskAsync(new { language = "en", question = "" }, visitor)).StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        }

        var limited = await AskAsync(new { language = "en", question = "" }, visitor);

        limited.StatusCode.ShouldBe(StatusCodes.Status429TooManyRequests);
        (await limited.ReadProblemCodeAsync()).ShouldBe(ErrorCodes.RateLimited);
        limited.Headers.RetryAfter.ToString().ShouldNotBeEmpty();
    }

    private async Task<HttpResponse> AskAsync(object question, IPAddress? from = null) => (await factory.SendAsync(
        HttpMethods.Post, _path, question, from, request => request.Headers["Sec-Fetch-Site"] = "same-origin")).Response;

    /// <summary>
    /// The app checks its index when it starts, but in a test run that is before the tables exist. Asking again is cheap
    /// for whoever comes second: nothing has changed, so nothing is computed.
    /// </summary>
    private async Task WaitForTheIndexAsync()
    {
        var jobs = factory.Services.GetRequiredService<ContentIndexJobs>();
        jobs.Enqueue(ContentIndexJob.Everything(rebuild: false));

        var deadline = DateTimeOffset.UtcNow.AddSeconds(60);
        while (jobs.IsBusy)
        {
            (DateTimeOffset.UtcNow < deadline).ShouldBeTrue("The content index was not ready in time.");
            await Task.Delay(100, Ct);
        }
    }

    private static async Task<JsonElement> ReadEventAsync(StreamReader reader)
    {
        var line = await reader.ReadLineAsync(Ct).AsTask().WaitAsync(TimeSpan.FromSeconds(10), Ct);
        await reader.ReadLineAsync(Ct);
        return JsonDocument.Parse(line!["data: ".Length..]).RootElement.Clone();
    }

    // One event = one "data: {json}" line and an empty one.
    private static async Task<List<JsonElement>> ReadEventsAsync(HttpResponse response)
    {
        using var reader = new StreamReader(response.Body);
        var body = await reader.ReadToEndAsync(Ct);
        return
        [
            .. body.Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
                .Select(block => JsonDocument.Parse(block["data: ".Length..]).RootElement.Clone()),
        ];
    }
}
