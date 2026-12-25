using PersonalSite.Domain.Demos;

namespace PersonalSite.UnitTests.Demos;

public sealed class CinemaSeatTests
{
    private const string _anna = "anna";
    private const string _ben = "ben";
    private static readonly DateTimeOffset _now = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan _hold = TimeSpan.FromMinutes(3);

    [Fact]
    public void Hold_FreeSeat_IsTheirsUntilTheTimeIsUp()
    {
        var seat = Seat();

        seat.Hold(_anna, _now, _hold);

        seat.IsHeldBy(_anna, _now).ShouldBeTrue();
        seat.IsAvailableTo(_anna, _now).ShouldBeTrue();
        seat.IsAvailableTo(_ben, _now).ShouldBeFalse();
        seat.IsAvailableTo(_ben, _now + _hold).ShouldBeTrue();
    }

    [Fact]
    public void Hold_AfterAnotherHoldEnded_ChangesHands()
    {
        var seat = Seat();
        seat.Hold(_anna, _now, _hold);

        seat.Hold(_ben, _now + _hold, _hold);

        seat.IsHeldBy(_ben, _now + _hold).ShouldBeTrue();
        seat.IsHeldBy(_anna, _now + _hold).ShouldBeFalse();
    }

    [Fact]
    public void Buy_SeatHeldBySomebodyElse_Throws()
    {
        var seat = Seat();
        seat.Hold(_anna, _now, _hold);

        Should.Throw<InvalidOperationException>(() => seat.Buy(_ben, _now));

        seat.IsHeldBy(_anna, _now).ShouldBeTrue();
    }

    [Fact]
    public void Buy_OwnSeatTwice_ThrowsTheSecondTime()
    {
        var seat = Seat();
        seat.Hold(_anna, _now, _hold);
        seat.Buy(_anna, _now);

        Should.Throw<InvalidOperationException>(() => seat.Buy(_anna, _now));

        seat.Status.ShouldBe(CinemaSeatStatus.Sold);
        seat.HeldUntil.ShouldBeNull();
    }

    [Fact]
    public void Release_OwnHoldOnly()
    {
        var seat = Seat();
        seat.Hold(_anna, _now, _hold);

        seat.Release(_ben);
        seat.Status.ShouldBe(CinemaSeatStatus.Held);
        seat.Release(_anna);

        seat.Status.ShouldBe(CinemaSeatStatus.Free);
        seat.VisitorId.ShouldBeNull();
        seat.HeldUntil.ShouldBeNull();
    }

    [Fact]
    public void Release_BoughtSeat_StaysSold()
    {
        var seat = Seat();
        seat.Buy(_anna, _now);

        seat.Release(_anna);

        seat.Status.ShouldBe(CinemaSeatStatus.Sold);
    }

    private static CinemaSeat Seat() => new(row: 4, number: 7, CinemaSeatStatus.Free);
}
