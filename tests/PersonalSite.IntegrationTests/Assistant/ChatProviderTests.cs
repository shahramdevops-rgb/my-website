using System.ClientModel;
using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PersonalSite.Infrastructure;

namespace PersonalSite.IntegrationTests.Assistant;

/// <summary>
/// The client of the outside model against a real web server that speaks OpenAI's API: what is sent, how the stream is read,
/// and what happens when the provider is in trouble.
/// </summary>
public sealed class ChatProviderTests : IAsyncLifetime
{
    private readonly ConcurrentQueue<(string Path, string Authorization, JsonElement Body)> _calls = new();
    private readonly Queue<int> _failures = new();
    private WebApplication _server = null!;
    private ServiceProvider _services = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private IChatClient Client => _services.GetRequiredService<IChatClient>();

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _server = builder.Build();
        _server.MapPost("/{**path}", AnswerAsync);
        await _server.StartAsync(Ct);

        var url = _server.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        _services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Ai:Chat:Endpoint"] = $"{url}/v1",
                    ["Ai:Chat:ApiKey"] = "secret-key",
                    ["Ai:Chat:Model"] = "small-model",
                })
                .Build())
            .AddInfrastructure()
            .BuildServiceProvider();
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await _server.DisposeAsync();
    }

    [Fact]
    public async Task Stream_Question_SendsItAndReadsTextModelAndTokens()
    {
        var updates = await AskAsync();

        string.Concat(updates.Select(update => update.Text)).ShouldBe("مهدی builds APIs [1].");
        updates.ShouldContain(update => update.ModelId == "small-model-2026");
        var usage = updates.SelectMany(update => update.Contents).OfType<UsageContent>().ShouldHaveSingleItem().Details;
        (usage.InputTokenCount, usage.OutputTokenCount).ShouldBe((900, 12));

        var (path, authorization, body) = _calls.ShouldHaveSingleItem();
        path.ShouldBe("/v1/chat/completions");
        authorization.ShouldBe("Bearer secret-key");
        body.GetProperty("model").GetString().ShouldBe("small-model");
        body.GetProperty("stream").GetBoolean().ShouldBeTrue();
        // Without it the provider doesn't say what the answer cost, and the budget would only know the reservation.
        body.GetProperty("stream_options").GetProperty("include_usage").GetBoolean().ShouldBeTrue();
        body.GetProperty("max_completion_tokens").GetInt32().ShouldBe(600);
        body.GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("role").GetString()).ShouldBe(["system", "user"]);
        // Nothing about the visitor, nothing else either.
        body.EnumerateObject().Select(member => member.Name)
            .ShouldBe(["model", "stream", "stream_options", "max_completion_tokens", "messages"], ignoreOrder: true);
    }

    [Fact]
    public async Task Stream_OneHiccup_IsTriedOnceMore()
    {
        _failures.Enqueue(StatusCodes.Status503ServiceUnavailable);

        var updates = await AskAsync();

        updates.ShouldNotBeEmpty();
        _calls.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(StatusCodes.Status503ServiceUnavailable, 2)]
    [InlineData(StatusCodes.Status401Unauthorized, 1)]
    public async Task Stream_ProviderInTrouble_ThrowsInsteadOfTryingForEver(int status, int calls)
    {
        for (var i = 0; i < 5; i++)
        {
            _failures.Enqueue(status);
        }

        (await Should.ThrowAsync<ClientResultException>(AskAsync)).Status.ShouldBe(status);

        _calls.Count.ShouldBe(calls);
    }

    private async Task<List<ChatResponseUpdate>> AskAsync() => await Client
        .GetStreamingResponseAsync(
            [new ChatMessage(ChatRole.System, "Rules"), new ChatMessage(ChatRole.User, "Question: What does Mahdi build?")],
            new ChatOptions { MaxOutputTokens = 600 },
            Ct)
        .ToListAsync(Ct);

    private async Task AnswerAsync(HttpContext context)
    {
        using var body = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted);
        _calls.Enqueue((context.Request.Path, context.Request.Headers.Authorization.ToString(), body.RootElement.Clone()));

        if (_failures.TryDequeue(out var status))
        {
            context.Response.StatusCode = status;
            return;
        }

        context.Response.ContentType = "text/event-stream";
        foreach (var piece in (string[])["مهدی ", "builds APIs", " [1]."])
        {
            await SendAsync(new { choices = new[] { new { index = 0, delta = new { role = "assistant", content = piece } } } });
        }

        await SendAsync(new { choices = new[] { new { index = 0, delta = new { }, finish_reason = "stop" } } });
        await SendAsync(new { choices = Array.Empty<object>(), usage = new { prompt_tokens = 900, completion_tokens = 12, total_tokens = 912 } });
        await context.Response.WriteAsync("data: [DONE]\n\n", context.RequestAborted);

        async Task SendAsync(object part)
        {
            var json = JsonSerializer.SerializeToNode(part)!.AsObject();
            json["id"] = "answer-1";
            json["object"] = "chat.completion.chunk";
            json["created"] = 1_766_000_000;
            json["model"] = "small-model-2026";
            await context.Response.WriteAsync($"data: {json.ToJsonString()}\n\n", context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
        }
    }
}
