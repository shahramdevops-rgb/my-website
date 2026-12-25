using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PersonalSite.Api.Configuration;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Demos;
using PersonalSite.Application.Projects;
using PersonalSite.Domain.Common;
using PersonalSite.Domain.Demos;
using PersonalSite.Domain.Projects;
using PersonalSite.Infrastructure.Demos;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.IntegrationTests.Infrastructure;
using PersonalSite.IntegrationTests.Projects;

namespace PersonalSite.IntegrationTests.Demos;

/// <summary>
/// The demos' sandboxes (P6-T10) on real PostgreSQL. There is one sandbox per demo in the whole database, so every test
/// that resets one is in this class (xUnit runs the tests of a class one after another) and first sets its last reset.
/// </summary>
public sealed class DemoSandboxTests(WebAppFactory factory)
{
    private const int _seatCount = 96;
    private const int _memberCount = 20;
    private const int _lockerCount = 30;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reset_CinemaAfterVisitorsChangedIt_BringsBackTheSameHall()
    {
        await SetLastResetAsync(DemoKey.Cinema, null);
        (await ResetAsync("cinema")).Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        var start = await SeatsAsync();
        await QueryAsync(db => db.CinemaSeats.Where(seat => seat.Row <= 3).ExecuteDeleteAsync(Ct));
        await QueryAsync(db => db.CinemaSeats.ExecuteUpdateAsync(set => set.SetProperty(seat => seat.Status, CinemaSeatStatus.Sold), Ct));
        await SetLastResetAsync(DemoKey.Cinema, null);

        var context = await ResetAsync("cinema");

        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        var body = await context.Response.ReadJsonAsync();
        (body.GetProperty("nextResetAllowedAt").GetDateTimeOffset() - body.GetProperty("resetAt").GetDateTimeOffset())
            .ShouldBe(TimeSpan.FromMinutes(1));
        var seats = await SeatsAsync();
        seats.ShouldBe(start);
        seats.Count.ShouldBe(_seatCount);
        seats.ShouldContain(seat => seat.Status == CinemaSeatStatus.Free);
        seats.ShouldContain(seat => seat.Status == CinemaSeatStatus.Sold);
    }

    [Fact]
    public async Task Reset_GymAfterACheckIn_ForgetsItAndLeavesTheOtherDemoAlone()
    {
        await SetLastResetAsync(DemoKey.Gym, null);
        await ResetAsync("gym");
        var start = await QueryAsync(db => db.GymCheckIns.CountAsync(Ct));
        await QueryAsync(async db =>
        {
            db.GymCheckIns.Add(new GymCheckIn(memberNumber: 1, lockerNumber: 1, DateTimeOffset.UtcNow));
            return await db.SaveChangesAsync(Ct);
        });
        var cinemaReset = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        await SetLastResetAsync(DemoKey.Cinema, cinemaReset);
        await SetLastResetAsync(DemoKey.Gym, null);

        (await ResetAsync("gym")).Response.StatusCode.ShouldBe(StatusCodes.Status200OK);

        (await QueryAsync(db => db.GymCheckIns.CountAsync(Ct))).ShouldBe(start);
        (await QueryAsync(db => db.GymCheckIns.AnyAsync(checkIn => checkIn.MemberNumber == 1, Ct))).ShouldBeFalse();
        (await QueryAsync(db => db.GymMembers.CountAsync(Ct))).ShouldBe(_memberCount);
        (await QueryAsync(db => db.GymLockers.CountAsync(Ct))).ShouldBe(_lockerCount);
        (await LastResetAsync(DemoKey.Cinema)).ShouldBe(cinemaReset);
    }

    [Fact]
    public async Task Reset_SecondOneAtOnce_Returns409AndChangesNothing()
    {
        await SetLastResetAsync(DemoKey.Cinema, null);
        await ResetAsync("cinema");
        await QueryAsync(db => db.CinemaSeats.Where(seat => seat.Row == 1).ExecuteDeleteAsync(Ct));

        // Another visitor: the cooldown belongs to the sandbox, not to an address.
        var context = await ResetAsync("cinema");

        context.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        (await context.Response.ReadProblemCodeAsync()).ShouldBe(DemoErrors.ResetCooldown.Code);
        (await QueryAsync(db => db.CinemaSeats.AnyAsync(seat => seat.Row == 1, Ct))).ShouldBeFalse();
    }

    [Fact]
    public async Task Reset_ManyAtTheSameMoment_ExactlyOneWins()
    {
        await SetLastResetAsync(DemoKey.Gym, null);

        var contexts = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => ResetAsync("gym")));

        contexts.Count(context => context.Response.StatusCode == StatusCodes.Status200OK).ShouldBe(1);
        contexts.Count(context => context.Response.StatusCode == StatusCodes.Status409Conflict).ShouldBe(11);
        (await QueryAsync(db => db.GymMembers.CountAsync(Ct))).ShouldBe(_memberCount);
    }

    [Theory]
    [InlineData("theater")]
    // What the built-in enum binding would let through.
    [InlineData("1")]
    [InlineData("99")]
    [InlineData("Cinema")]
    public async Task Reset_UnknownDemo_Returns400(string key)
    {
        var context = await ResetAsync(key);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task DemoRequests_MoreThanLimitFromOneAddress_Return429OnlyForThatAddress()
    {
        var address = ApiRequests.NewClientAddress();
        for (var i = 0; i < RateLimiting.PublicApiPermitLimit; i++)
        {
            // Refused as unknown, but counted: the limit comes before the endpoint, so it costs no database work.
            (await factory.SendAsync(HttpMethods.Post, "/api/demos/theater/reset", from: address))
                .Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        }

        var limited = await factory.SendAsync(HttpMethods.Post, "/api/demos/cinema/reset", from: address);
        var other = await factory.SendAsync(HttpMethods.Post, "/api/demos/theater/reset");

        limited.Response.StatusCode.ShouldBe(StatusCodes.Status429TooManyRequests);
        (await limited.Response.ReadProblemCodeAsync()).ShouldBe(ErrorCodes.RateLimited);
        limited.Response.Headers.RetryAfter.ToString().ShouldNotBeEmpty();
        other.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
    }

    public static TheoryData<string?, string, bool> Nights => new()
    {
        // last reset, now, due (a new demo day starts at 00:30 UTC)
        { null, "2026-12-25T12:00:00Z", true },
        { "2026-12-24T23:00:00Z", "2026-12-25T00:29:00Z", false },
        { "2026-12-24T23:00:00Z", "2026-12-25T00:31:00Z", true },
        { "2026-12-25T00:31:00Z", "2026-12-25T23:59:00Z", false },
        // The API was down for two nights.
        { "2026-12-22T10:00:00Z", "2026-12-25T00:10:00Z", true },
    };

    [Theory]
    [MemberData(nameof(Nights))]
    public async Task ResetDue_LastResetAndNow_ResetsOncePerNight(string? lastReset, string now, bool due)
    {
        var clock = new FixedClock(Time(now));
        await SetLastResetAsync(DemoKey.Cinema, lastReset is null ? null : Time(lastReset));
        await SetLastResetAsync(DemoKey.Gym, clock.GetUtcNow());

        var first = await QueryAsync(db => Service(db, clock).ResetDueAsync(Ct));
        var second = await QueryAsync(db => Service(db, clock).ResetDueAsync(Ct));

        first.ShouldBe(due ? [DemoKey.Cinema] : []);
        second.ShouldBeEmpty();
    }

    [Fact]
    public async Task ResetDue_FailsHalfway_KeepsTheOldRowsAndStaysDue()
    {
        await SetLastResetAsync(DemoKey.Gym, DateTimeOffset.UtcNow);
        await SetLastResetAsync(DemoKey.Cinema, null);
        await ResetAsync("cinema");
        await SetLastResetAsync(DemoKey.Cinema, null);

        await Should.ThrowAsync<InvalidOperationException>(() => QueryAsync(db =>
        {
            // The context already knows a seat 1/1, so adding the new one throws: after the old rows were deleted.
            db.CinemaSeats.Attach(new CinemaSeat(1, 1, CinemaSeatStatus.Free));
            return Service(db, TimeProvider.System).ResetDueAsync(Ct);
        }));

        (await QueryAsync(db => db.CinemaSeats.CountAsync(Ct))).ShouldBe(_seatCount);
        (await LastResetAsync(DemoKey.Cinema)).ShouldBeNull();
    }

    [Fact]
    public async Task Job_EmptySandboxes_FillsThemAtStart()
    {
        await QueryAsync(db => db.CinemaSeats.ExecuteDeleteAsync(Ct));
        await SetLastResetAsync(DemoKey.Cinema, null);
        await SetLastResetAsync(DemoKey.Gym, null);
        using var job = new DemoResetJob(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new DemoOptions()),
            TimeProvider.System,
            NullLogger<DemoResetJob>.Instance);

        await job.StartAsync(Ct);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        while (await LastResetAsync(DemoKey.Cinema) is null || await LastResetAsync(DemoKey.Gym) is null)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(25), timeout.Token);
        }

        await job.StopAsync(Ct);

        (await QueryAsync(db => db.CinemaSeats.CountAsync(Ct))).ShouldBe(_seatCount);
        (await QueryAsync(db => db.GymMembers.CountAsync(Ct))).ShouldBe(_memberCount);
    }

    [Fact]
    public async Task GymCheckIn_LockerAlreadyTaken_IsRefusedByTheDatabase()
    {
        await SetLastResetAsync(DemoKey.Gym, null);
        await ResetAsync("gym");
        var taken = await QueryAsync(db => db.GymCheckIns.Select(checkIn => checkIn.LockerNumber).FirstAsync(Ct));

        await Should.ThrowAsync<DbUpdateException>(() => QueryAsync(async db =>
        {
            db.GymCheckIns.Add(new GymCheckIn(memberNumber: 1, taken, DateTimeOffset.UtcNow));
            return await db.SaveChangesAsync(Ct);
        }));
    }

    /// <summary>
    /// Sandbox data can't turn up in the site's content: the demo tables live in their own schema, no foreign key links
    /// the two sides, and what the content services query through doesn't have them.
    /// </summary>
    [Fact]
    public async Task Model_DemoTables_AreCutOffFromTheContent()
    {
        var entities = await QueryAsync(db => Task.FromResult(db.Model.GetEntityTypes().ToList()));

        entities.Count(entity => IsDemo(entity.ClrType)).ShouldBe(5);
        entities.ShouldAllBe(entity => (entity.GetSchema() == "demo") == IsDemo(entity.ClrType));
        entities.SelectMany(entity => entity.GetForeignKeys())
            .ShouldAllBe(key => IsDemo(key.DeclaringEntityType.ClrType) == IsDemo(key.PrincipalEntityType.ClrType));
        typeof(IAppDbContext).GetProperties()
            .SelectMany(property => property.PropertyType.GetGenericArguments())
            .ShouldAllBe(type => !IsDemo(type));
    }

    [Fact]
    public async Task Reset_ProjectWithADemo_LeavesTheProjectAlone()
    {
        var command = ProjectAdminServiceTests.NewCommand(Language.En) with { DemoKey = DemoKey.Gym };
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            (await scope.ServiceProvider.GetRequiredService<ProjectAdminService>().CreateAsync(command, Ct)).ShouldSucceed();
        }

        await SetLastResetAsync(DemoKey.Gym, null);
        (await ResetAsync("gym")).Response.StatusCode.ShouldBe(StatusCodes.Status200OK);

        var project = await factory.SendAsync(HttpMethods.Get, $"/api/projects/en/{command.Slug}");
        project.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    private static bool IsDemo(Type type) => type.Namespace == typeof(CinemaSeat).Namespace;

    /// <summary>Asks for a reset over HTTP, each time as another visitor.</summary>
    private Task<HttpContext> ResetAsync(string key) => factory.SendAsync(HttpMethods.Post, $"/api/demos/{key}/reset");

    private async Task<List<(int Row, int Number, CinemaSeatStatus Status)>> SeatsAsync() =>
        await QueryAsync(async db => (await db.CinemaSeats.AsNoTracking().OrderBy(seat => seat.Row).ThenBy(seat => seat.Number).ToListAsync(Ct))
            .ConvertAll(seat => (seat.Row, seat.Number, seat.Status)));

    private Task<int> SetLastResetAsync(DemoKey key, DateTimeOffset? at) =>
        QueryAsync(db => db.DemoSandboxes.Where(sandbox => sandbox.Key == key)
            .ExecuteUpdateAsync(set => set.SetProperty(sandbox => sandbox.LastResetAt, at), Ct));

    private Task<DateTimeOffset?> LastResetAsync(DemoKey key) =>
        QueryAsync(db => db.DemoSandboxes.Where(sandbox => sandbox.Key == key).Select(sandbox => sandbox.LastResetAt).SingleAsync(Ct));

    /// <summary>One piece of work on a context of its own, like one request.</summary>
    private async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private static DemoSandboxService Service(AppDbContext db, TimeProvider clock) => new(db, Options.Create(new DemoOptions()), clock);

    private static DateTimeOffset Time(string value) =>
        DateTimeOffset.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
