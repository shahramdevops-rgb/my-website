using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Api.Demos;
using PersonalSite.Application.Demos;
using PersonalSite.Domain.Demos;
using PersonalSite.Domain.Projects;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Demos;

/// <summary>
/// The cinema demo (P6-T11) over HTTP on real PostgreSQL, because the point of it is what the database's locks do. Every
/// test starts with a freshly filled hall.
/// </summary>
[Collection(SharedSandboxTests.Name)]
public sealed class CinemaDemoTests(WebAppFactory factory) : IAsyncLifetime
{
    private const string _cinema = "/api/demos/cinema";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await QueryAsync(db => db.DemoSandboxes.Where(sandbox => sandbox.Key == DemoKey.Cinema)
            .ExecuteUpdateAsync(set => set.SetProperty(sandbox => sandbox.LastResetAt, (DateTimeOffset?)null), Ct));
        (await factory.SendAsync(HttpMethods.Post, "/api/demos/cinema/reset")).Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Buy_ManyVisitorsAtTheSameMoment_ExactlyOneGetsTheSeat()
    {
        const int visitors = 25;

        // Several rounds: one lucky order proves nothing.
        for (var number = 1; number <= 5; number++)
        {
            var seat = new SeatPlace(1, number);

            var contexts = await Task.WhenAll(Enumerable.Range(0, visitors).Select(_ => BuyAsync(NewVisitor(), seat)));

            contexts.Count(context => context.Response.StatusCode == StatusCodes.Status200OK).ShouldBe(1);
            var losers = contexts.Where(context => context.Response.StatusCode != StatusCodes.Status200OK).ToList();
            losers.Count.ShouldBe(visitors - 1);
            foreach (var loser in losers)
            {
                loser.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
                (await loser.Response.ReadProblemCodeAsync()).ShouldBe(DemoErrors.SeatTaken.Code);
            }
        }
    }

    [Fact]
    public async Task Buy_OverlappingSeatsInOppositeOrder_NeverDeadlocksAndNeverSplits()
    {
        SeatPlace[] forwards = [new(1, 1), new(1, 2), new(1, 3), new(1, 4)];
        SeatPlace[] backwards = [new(1, 5), new(1, 4), new(1, 3), new(1, 2)];

        var contexts = await Task.WhenAll(Enumerable.Range(0, 24)
            .Select(i => BuyAsync(NewVisitor(), i % 2 == 0 ? forwards : backwards)));

        // A deadlock would be a 500. One buyer got four seats; everybody else got none, not even the free fifth one.
        contexts.Select(context => context.Response.StatusCode).Order().ShouldBe(
            [StatusCodes.Status200OK, .. Enumerable.Repeat(StatusCodes.Status409Conflict, 23)]);
        (await QueryAsync(db => db.CinemaSeats.CountAsync(seat => seat.Row == 1 && seat.Status == CinemaSeatStatus.Sold, Ct))).ShouldBe(4);
    }

    [Fact]
    public async Task Buy_WhileTheHallIsReset_AnswersEverybodyAndLeavesAWholeHall()
    {
        await QueryAsync(db => db.DemoSandboxes.ExecuteUpdateAsync(set => set.SetProperty(sandbox => sandbox.LastResetAt, (DateTimeOffset?)null), Ct));

        var buyers = Enumerable.Range(1, 12).Select(number => BuyAsync(NewVisitor(), new SeatPlace(1, number)));
        var contexts = await Task.WhenAll([.. buyers, factory.SendAsync(HttpMethods.Post, "/api/demos/cinema/reset")]);

        contexts.ShouldAllBe(context => context.Response.StatusCode == StatusCodes.Status200OK);
        (await QueryAsync(db => db.CinemaSeats.CountAsync(Ct))).ShouldBe(96);
    }

    [Fact]
    public async Task Hold_ThenBuy_AddsUpThePriceAndShowsEachVisitorTheirOwnView()
    {
        var (anna, ben) = (NewVisitor(), NewVisitor());
        // Row 1 costs 80,000, row 8 150,000.
        await HoldAsync(anna, 1, 1);
        var held = await (await HoldAsync(anna, 8, 1)).Response.ReadJsonAsync();

        var benHeld = await HallAsync(ben);
        var bought = await BuyAsync(anna, new SeatPlace(1, 1), new SeatPlace(8, 1));

        StateOf(held, 1, 1).ShouldBe("yours");
        held.GetProperty("holdSecondsLeft").GetInt32().ShouldBeInRange(1, (int)CinemaService.HoldDuration.TotalSeconds);
        StateOf(benHeld, 1, 1).ShouldBe("held");
        benHeld.GetProperty("holdSecondsLeft").ValueKind.ShouldBe(JsonValueKind.Null);
        bought.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        (await bought.Response.ReadJsonAsync()).GetProperty("total").GetInt32().ShouldBe(230_000);
        var annaAfter = await HallAsync(anna);
        StateOf(annaAfter, 1, 1).ShouldBe("bought");
        annaAfter.GetProperty("holdSecondsLeft").ValueKind.ShouldBe(JsonValueKind.Null);
        StateOf(await HallAsync(ben), 1, 1).ShouldBe("sold");
    }

    [Fact]
    public async Task Hold_SeatOfSomebodyElse_Returns409ForHoldAndPurchase()
    {
        var (anna, ben) = (NewVisitor(), NewVisitor());
        await HoldAsync(anna, 1, 1);

        var hold = await HoldAsync(ben, 1, 1);
        var purchase = await BuyAsync(ben, new SeatPlace(1, 1));

        hold.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        (await hold.Response.ReadProblemCodeAsync()).ShouldBe(DemoErrors.SeatTaken.Code);
        purchase.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Hold_TimeIsUp_TheSeatIsFreeForOthers()
    {
        var (anna, ben) = (NewVisitor(), NewVisitor());
        await HoldAsync(anna, 1, 1);
        await QueryAsync(db => db.CinemaSeats.Where(seat => seat.VisitorId == anna)
            .ExecuteUpdateAsync(set => set.SetProperty(seat => seat.HeldUntil, DateTimeOffset.UtcNow.AddSeconds(-1)), Ct));

        StateOf(await HallAsync(anna), 1, 1).ShouldBe("free");
        (await HoldAsync(ben, 1, 1)).Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        (await BuyAsync(anna, new SeatPlace(1, 1))).Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Hold_OneMoreThanAllowed_Returns409UntilOneIsGivenBack()
    {
        var anna = NewVisitor();
        for (var number = 1; number <= CinemaService.MaxSeats; number++)
        {
            (await HoldAsync(anna, 1, number)).Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        }

        var tooMany = await HoldAsync(anna, 1, CinemaService.MaxSeats + 1);
        // Holding one of them again is no seat more.
        var again = await HoldAsync(anna, 1, 1);
        var released = await SendAsync(HttpMethods.Delete, $"{_cinema}/seats/1/1/hold", anna);
        var afterwards = await HoldAsync(anna, 1, CinemaService.MaxSeats + 1);

        tooMany.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        (await tooMany.Response.ReadProblemCodeAsync()).ShouldBe(DemoErrors.TooManySeats.Code);
        again.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        StateOf(await released.Response.ReadJsonAsync(), 1, 1).ShouldBe("free");
        afterwards.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Release_SeatOfSomebodyElse_ChangesNothing()
    {
        var (anna, ben) = (NewVisitor(), NewVisitor());
        await HoldAsync(anna, 1, 1);

        var context = await SendAsync(HttpMethods.Delete, $"{_cinema}/seats/1/1/hold", ben);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        StateOf(await HallAsync(anna), 1, 1).ShouldBe("yours");
    }

    [Fact]
    public async Task Requests_SeatsThatMakeNoSense_AreRefused()
    {
        var anna = NewVisitor();
        SeatPlace[] tooMany = [.. Enumerable.Range(1, CinemaService.MaxSeats + 1).Select(number => new SeatPlace(1, number))];

        (await BuyAsync(anna)).Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        (await BuyAsync(anna, tooMany)).Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        (await BuyAsync(anna, new SeatPlace(1, 1), new SeatPlace(1, 1))).Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        // One real seat and one that doesn't exist: all or nothing.
        (await BuyAsync(anna, new SeatPlace(1, 1), new SeatPlace(99, 1))).Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        (await HoldAsync(anna, 99, 1)).Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        StateOf(await HallAsync(anna), 1, 1).ShouldBe("free");
    }

    [Fact]
    public async Task GetHall_FirstVisit_SetsTheCookieAndShowsNoVisitorId()
    {
        var anna = NewVisitor();
        await HoldAsync(anna, 1, 1);

        var context = await factory.SendAsync(HttpMethods.Get, _cinema);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        context.Response.Headers.SetCookie.ToString().ShouldStartWith($"{DemoSession.CookieName}=");
        context.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        var body = (await context.Response.ReadJsonAsync()).GetRawText();
        body.ShouldNotContain(anna);
        body.ShouldNotContain("visitor", Case.Insensitive);
    }

    private static string NewVisitor() => Guid.NewGuid().ToString("N");

    private Task<HttpContext> HoldAsync(string visitor, int row, int number) =>
        SendAsync(HttpMethods.Put, $"{_cinema}/seats/{row}/{number}/hold", visitor);

    private Task<HttpContext> BuyAsync(string visitor, params SeatPlace[] seats) =>
        SendAsync(HttpMethods.Post, $"{_cinema}/purchases", visitor, new { seats = seats.Select(seat => new { row = seat.Row, number = seat.Number }) });

    private async Task<JsonElement> HallAsync(string visitor) =>
        await (await SendAsync(HttpMethods.Get, _cinema, visitor)).Response.ReadJsonAsync();

    private Task<HttpContext> SendAsync(string method, string path, string visitor, object? json = null) =>
        factory.SendAsync(method, path, json, configure: request => request.Headers.Cookie = $"{DemoSession.CookieName}={visitor}");

    private static string? StateOf(JsonElement hall, int row, int number) =>
        hall.GetProperty("seats").EnumerateArray()
            .Single(seat => seat.GetProperty("row").GetInt32() == row && seat.GetProperty("number").GetInt32() == number)
            .GetProperty("state").GetString();

    private async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
