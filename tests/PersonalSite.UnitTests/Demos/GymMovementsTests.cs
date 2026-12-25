using PersonalSite.Application.Demos;
using PersonalSite.Domain.Demos;

namespace PersonalSite.UnitTests.Demos;

public sealed class GymMovementsTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void LatestMovements_SeveralVisits_AreInOrderWithTheNumberInsideAfterEach()
    {
        GymCheckIn[] visits = [Visit(1, came: 0, left: 30), Visit(2, came: 10), Visit(3, came: 20, left: 25), Visit(4, came: 40)];

        var movements = GymService.LatestMovements(visits, count: 24);

        movements.Select(movement => (movement.MemberNumber, movement.Kind, movement.Inside)).ShouldBe(
        [
            (1, GymMovementKind.In, 1),
            (2, GymMovementKind.In, 2),
            (3, GymMovementKind.In, 3),
            (3, GymMovementKind.Out, 2),
            (1, GymMovementKind.Out, 1),
            (4, GymMovementKind.In, 2),
        ]);
    }

    [Fact]
    public void LatestMovements_MoreThanAskedFor_KeepsTheNewestAndTheirNumbers()
    {
        GymCheckIn[] visits = [Visit(1, came: 0), Visit(2, came: 10), Visit(3, came: 20, left: 25)];

        var movements = GymService.LatestMovements(visits, count: 2);

        movements.Select(movement => (movement.MemberNumber, movement.Kind, movement.Inside))
            .ShouldBe([(3, GymMovementKind.In, 3), (3, GymMovementKind.Out, 2)]);
    }

    [Fact]
    public void LatestMovements_CameAndLeftAtTheSameInstant_CameFirst()
    {
        var movements = GymService.LatestMovements([Visit(1, came: 0, left: 0)], count: 24);

        movements.Select(movement => (movement.Kind, movement.Inside)).ShouldBe([(GymMovementKind.In, 1), (GymMovementKind.Out, 0)]);
    }

    private static GymCheckIn Visit(int member, int came, int? left = null) =>
        new(member, lockerNumber: member, _start.AddMinutes(came), left is { } minutes ? _start.AddMinutes(minutes) : null);
}
