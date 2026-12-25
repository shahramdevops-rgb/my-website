using System.Net;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Application.Demos;
using PersonalSite.Domain.Projects;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Demos;

/// <summary>
/// The gym demo (P6-T12) over HTTP on real PostgreSQL: its unique indexes decide who gets a locker, and its watchers must
/// see what others did. Every test starts with a freshly filled gym.
/// </summary>
[Collection(SharedSandboxTests.Name)]
public sealed class GymDemoTests(WebAppFactory factory) : IAsyncLifetime
{
    private const string _gym = "/api/demos/gym";
    private const string _stream = $"{_gym}/stream";

    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(10);

    // As DemoSeeder leaves the gym.
    private static readonly int[] _freeLockers = [1, 2, 3, 5, 8, 9, 14, 15];
    private static readonly int[] _membersOutside = [1, 3, 4, 6, 8, 10, 11, 13, 14, 15, 17, 18, 20];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task CheckIn_ManyMembersForOneLocker_ExactlyOneGetsIt()
    {
        // Several rounds: one lucky order proves nothing.
        foreach (var locker in _freeLockers)
        {
            var contexts = await Task.WhenAll(_membersOutside.Select(member => CheckInAsync(member, locker)));

            var (_, losers) = SplitOneWinner(contexts);
            foreach (var loser in losers)
            {
                (await loser.Response.ReadProblemCodeAsync()).ShouldBe(DemoErrors.LockerTaken.Code);
            }

            // The winner goes home, so everybody is outside again for the next round.
            await CheckOutAsync(VisitIn(await GymAsync(), locker)!.Value.Id);
        }
    }

    [Fact]
    public async Task CheckIn_OneMemberIntoManyLockers_IsInsideOnce()
    {
        var contexts = await Task.WhenAll(_freeLockers.Select(locker => CheckInAsync(member: 1, locker)));

        var (_, losers) = SplitOneWinner(contexts);
        foreach (var loser in losers)
        {
            (await loser.Response.ReadProblemCodeAsync()).ShouldBe(DemoErrors.MemberInside.Code);
        }

        (await QueryAsync(db => db.GymCheckIns.CountAsync(visit => visit.MemberNumber == 1, Ct))).ShouldBe(1);
    }

    [Fact]
    public async Task CheckOut_ThenCheckInAgain_FreesTheLockerAndKeepsTheHistory()
    {
        await CheckInAsync(member: 1, locker: 1);
        var visit = VisitIn(await GymAsync(), 1)!.Value;
        visit.Member.ShouldBe(1);

        var afterwards = await (await CheckOutAsync(visit.Id)).Response.ReadJsonAsync();
        // The same member and the same locker once more: only an open visit is unique.
        (await CheckInAsync(member: 1, locker: 1)).Response.StatusCode.ShouldBe(StatusCodes.Status200OK);

        VisitIn(afterwards, 1).ShouldBeNull();
        var movements = (await GymAsync()).GetProperty("movements").EnumerateArray().TakeLast(3).ToList();
        movements.Select(movement => movement.GetProperty("kind").GetString()).ShouldBe((string[])["in", "out", "in"]);
        // Seven were inside at the start.
        movements.Select(movement => movement.GetProperty("inside").GetInt32()).ShouldBe([8, 7, 8]);
    }

    [Fact]
    public async Task CheckOut_VisitThatIsOver_LeavesTheLockersNextGuestAlone()
    {
        await CheckInAsync(member: 1, locker: 1);
        var first = VisitIn(await GymAsync(), 1)!.Value.Id;
        await CheckOutAsync(first);
        await CheckInAsync(member: 3, locker: 1);

        // A second tab still shows the first guest, and its visitor clicks "check out" now.
        var late = await CheckOutAsync(first);

        late.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        VisitIn(await late.Response.ReadJsonAsync(), 1)!.Value.Member.ShouldBe(3);
    }

    [Fact]
    public async Task CheckIn_UnknownMemberOrLocker_Returns404()
    {
        foreach (var context in new[] { await CheckInAsync(member: 99, locker: 1), await CheckInAsync(member: 1, locker: 99) })
        {
            context.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
            (await context.Response.ReadProblemCodeAsync()).ShouldBe(DemoErrors.UnknownMemberOrLocker.Code);
        }
    }

    [Fact]
    public async Task CheckIn_WhileTheGymIsReset_AnswersEverybodyAndLeavesAWholeGym()
    {
        await AllowResetAsync();

        var checkIns = _freeLockers.Zip(_membersOutside, (locker, member) => CheckInAsync(member, locker));
        var contexts = await Task.WhenAll([.. checkIns, factory.SendAsync(HttpMethods.Post, $"{_gym}/reset")]);

        contexts.ShouldAllBe(context => context.Response.StatusCode == StatusCodes.Status200OK);
        (await QueryAsync(db => db.GymMembers.CountAsync(Ct))).ShouldBe(20);
        (await QueryAsync(db => db.GymCheckIns.CountAsync(visit => visit.CheckedOutAt == null, Ct))).ShouldBeInRange(7, 15);
    }

    [Fact]
    public async Task Stream_ACheckInACheckOutAndAReset_ReachEveryWatcher()
    {
        await using var anna = await WatchAsync();
        await using var ben = await WatchAsync();
        Watcher[] both = [anna, ben];
        foreach (var watcher in both)
        {
            VisitIn(await watcher.NextAsync(), 1).ShouldBeNull();
        }

        await CheckInAsync(member: 1, locker: 1);
        foreach (var watcher in both)
        {
            VisitIn(await watcher.UntilAsync(gym => VisitIn(gym, 1) is not null), 1)!.Value.Member.ShouldBe(1);
        }

        await CheckOutAsync(VisitIn(await GymAsync(), 1)!.Value.Id);
        foreach (var watcher in both)
        {
            await watcher.UntilAsync(gym => VisitIn(gym, 1) is null);
        }

        await CheckInAsync(member: 1, locker: 1);
        await ResetAsync();
        foreach (var watcher in both)
        {
            await watcher.UntilAsync(gym => VisitIn(gym, 1) is not null);
            await watcher.UntilAsync(gym => VisitIn(gym, 1) is null);
        }
    }

    [Fact]
    public async Task Stream_ManyChangesAtTheSameMoment_EndsWithTheLastState()
    {
        await using var watcher = await WatchAsync();

        for (var round = 0; round < 3; round++)
        {
            await Task.WhenAll(_freeLockers.Zip(_membersOutside, (locker, member) => CheckInAsync(member, locker)));
            var full = await watcher.UntilAsync(gym => _freeLockers.All(locker => VisitIn(gym, locker) is not null));

            await Task.WhenAll(_freeLockers.Select(locker => CheckOutAsync(VisitIn(full, locker)!.Value.Id)));
            await watcher.UntilAsync(gym => _freeLockers.All(locker => VisitIn(gym, locker) is null));
        }
    }

    [Fact]
    public async Task Stream_ChangeBetweenTheReadAndTheWait_IsNotMissed()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var gym = scope.ServiceProvider.GetRequiredService<GymService>();
        await using var pictures = gym.WatchAsync(CancellationToken.None, Ct).GetAsyncEnumerator(Ct);
        (await pictures.MoveNextAsync()).ShouldBeTrue();

        // The loop has read the gym but isn't waiting yet: it goes on only when it is asked for the next picture.
        await CheckInAsync(member: 1, locker: 1);

        // Missed, it would come with the heartbeat, long after this test has lost its patience.
        (await pictures.MoveNextAsync().AsTask().WaitAsync(_patience, Ct)).ShouldBeTrue();
        pictures.Current.Lockers[0].Visit?.MemberNumber.ShouldBe(1);
    }

    [Fact]
    public async Task Stream_TellsBrowsersAndProxiesToPassEverythingOnAtOnce()
    {
        await using var watcher = await WatchAsync();

        watcher.Response.Content.Headers.ContentType?.MediaType.ShouldBe("text/event-stream");
        watcher.Response.Headers.CacheControl?.NoStore.ShouldBeTrue();
        // Without it a proxy that compresses collects events until a block is full, and the page gets none of them.
        watcher.Response.Headers.CacheControl?.NoTransform.ShouldBeTrue();
    }

    [Fact]
    public async Task Stream_AppIsStopping_EndsByItself()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        using var stopping = new CancellationTokenSource();
        var pictures = 0;

        await foreach (var _ in scope.ServiceProvider.GetRequiredService<GymService>().WatchAsync(stopping.Token, Ct))
        {
            pictures++;
            // Now the loop waits for a change that never comes; no exception may come out of it.
            stopping.CancelAfter(TimeSpan.FromMilliseconds(50));
        }

        pictures.ShouldBe(1);
    }

    [Fact]
    public async Task Stream_WatcherHangsUp_GivesItsPlaceBackAtOnce()
    {
        var feed = factory.Services.GetRequiredService<GymFeed>();
        await EventuallyAsync(() => feed.Watchers == 0);
        var watcher = await WatchAsync();
        await watcher.NextAsync();
        feed.Watchers.ShouldBe(1);
        // A browser always has a read open. Here it matters: the in-memory server finishes a write only when it has been
        // read, and the API should notice the hang-up while it waits, not while it writes.
        var openRead = watcher.NextAsync();
        await Task.Delay(TimeSpan.FromMilliseconds(200), Ct);

        await watcher.DisposeAsync();
        await openRead.ContinueWith(_ => { }, Ct, TaskContinuationOptions.None, TaskScheduler.Default);

        // Nothing changes in the gym, so no failing write tells the API; the heartbeat would, but later than this waits.
        await EventuallyAsync(() => feed.Watchers == 0);
    }

    [Fact]
    public async Task Stream_TooManyWatchers_Returns204UntilOneLeaves()
    {
        var feed = factory.Services.GetRequiredService<GymFeed>();
        List<Watcher> watchers = [];
        while (!feed.IsFull)
        {
            var watcher = await WatchAsync();
            await watcher.NextAsync();
            watchers.Add(watcher);
        }

        (await factory.SendAsync(HttpMethods.Get, _stream)).Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        watchers.Count.ShouldBeLessThanOrEqualTo(GymFeed.MaxWatchers);

        foreach (var watcher in watchers)
        {
            await watcher.DisposeAsync();
        }

        await EventuallyAsync(() => !feed.IsFull);
    }

    private static (HttpContext Winner, IReadOnlyList<HttpContext> Losers) SplitOneWinner(IReadOnlyCollection<HttpContext> contexts)
    {
        var winner = contexts.Where(context => context.Response.StatusCode == StatusCodes.Status200OK).ShouldHaveSingleItem();
        var losers = contexts.Where(context => context != winner).ToList();
        losers.ShouldAllBe(context => context.Response.StatusCode == StatusCodes.Status409Conflict);
        return (winner, losers);
    }

    private static (Guid Id, int Member)? VisitIn(JsonElement gym, int locker)
    {
        var visit = gym.GetProperty("lockers").EnumerateArray()
            .Single(item => item.GetProperty("number").GetInt32() == locker)
            .GetProperty("visit");
        return visit.ValueKind == JsonValueKind.Null
            ? null
            : (visit.GetProperty("id").GetGuid(), visit.GetProperty("memberNumber").GetInt32());
    }

    private static async Task EventuallyAsync(Func<bool> condition)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        timeout.CancelAfter(_patience);
        while (!condition())
        {
            await Task.Delay(20, timeout.Token);
        }
    }

    private Task<HttpContext> CheckInAsync(int member, int locker) =>
        factory.SendAsync(HttpMethods.Post, $"{_gym}/checkins", new { memberNumber = member, lockerNumber = locker });

    private Task<HttpContext> CheckOutAsync(Guid visitId) =>
        factory.SendAsync(HttpMethods.Post, $"{_gym}/checkins/{visitId}/checkout");

    private async Task<JsonElement> GymAsync() => await (await factory.SendAsync(HttpMethods.Get, _gym)).Response.ReadJsonAsync();

    private async Task ResetAsync()
    {
        await AllowResetAsync();
        (await factory.SendAsync(HttpMethods.Post, $"{_gym}/reset")).Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    private Task<int> AllowResetAsync() =>
        QueryAsync(db => db.DemoSandboxes.Where(sandbox => sandbox.Key == DemoKey.Gym)
            .ExecuteUpdateAsync(set => set.SetProperty(sandbox => sandbox.LastResetAt, (DateTimeOffset?)null), Ct));

    private async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private async Task<Watcher> WatchAsync()
    {
        var client = factory.Server.CreateClient();
        // Headers only: the body of this answer never ends.
        var response = await client.GetAsync(new Uri(_stream, UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return new Watcher(client, response, await response.Content.ReadAsStreamAsync(Ct));
    }

    /// <summary>A browser with the demo open: reads the events as they come.</summary>
    private sealed class Watcher(HttpClient client, HttpResponseMessage response, Stream body) : IAsyncDisposable
    {
        private readonly IAsyncEnumerator<SseItem<string>> _events = SseParser.Create(body).EnumerateAsync(Ct).GetAsyncEnumerator(Ct);

        public HttpResponseMessage Response => response;

        public async Task<JsonElement> NextAsync()
        {
            (await _events.MoveNextAsync().AsTask().WaitAsync(_patience, Ct)).ShouldBeTrue();
            using var document = JsonDocument.Parse(_events.Current.Data);
            return document.RootElement.Clone();
        }

        /// <summary>Changes may arrive together in one event, or one event may come again; what counts is that this state comes.</summary>
        public async Task<JsonElement> UntilAsync(Func<JsonElement, bool> condition)
        {
            while (true)
            {
                var gym = await NextAsync();
                if (condition(gym))
                {
                    return gym;
                }
            }
        }

        public ValueTask DisposeAsync()
        {
            response.Dispose();
            client.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
