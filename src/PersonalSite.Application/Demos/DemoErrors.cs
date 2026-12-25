using PersonalSite.Application.Common.Results;

namespace PersonalSite.Application.Demos;

/// <summary>Expected failures of the live demos. The codes are part of the API contract.</summary>
public static class DemoErrors
{
    /// <summary>
    /// A conflict (409), not "too many requests" (429): the demo was just reset, perhaps by somebody else, and this
    /// visitor did nothing too often.
    /// </summary>
    public static readonly Error ResetCooldown = new(
        "demo.reset_cooldown", "This demo was reset a moment ago; try again shortly.", ErrorKind.Conflict);

    /// <summary>Somebody else holds or bought the seat: the answer the loser of a race gets.</summary>
    public static readonly Error SeatTaken = new("demo.seat_taken", "One of the seats is already taken.", ErrorKind.Conflict);

    public static readonly Error TooManySeats = new(
        "demo.too_many_seats", $"A visitor may hold at most {CinemaService.MaxSeats} seats.", ErrorKind.Conflict);

    public static readonly Error SeatNotFound = new("demo.seat_not_found", "The hall has no such seat.", ErrorKind.NotFound);

    public static readonly Error InvalidSeats = new(
        "demo.invalid_seats", $"Name 1 to {CinemaService.MaxSeats} different seats.", ErrorKind.Validation);

    /// <summary>Somebody else gave the locker away first.</summary>
    public static readonly Error LockerTaken = new("demo.locker_taken", "The locker is already taken.", ErrorKind.Conflict);

    public static readonly Error MemberInside = new("demo.member_inside", "The member is already in the gym.", ErrorKind.Conflict);

    public static readonly Error UnknownMemberOrLocker = new(
        "demo.unknown_member_or_locker", "The gym has no such member or locker.", ErrorKind.NotFound);
}
