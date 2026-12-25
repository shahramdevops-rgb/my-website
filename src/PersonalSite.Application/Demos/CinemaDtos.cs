namespace PersonalSite.Application.Demos;

/// <summary>Where a seat is: row 1 is nearest to the screen, number 1 is at the left when you look at it.</summary>
public sealed record SeatPlace(int Row, int Number);

/// <summary>A seat as one visitor sees it. Who else has it is nobody's business, so it only says "not you".</summary>
public enum CinemaSeatState
{
    Free,

    /// <summary>Held by the visitor who asks.</summary>
    Yours,

    /// <summary>Held by somebody else, for a few minutes at most.</summary>
    Held,

    /// <summary>Bought by the visitor who asks.</summary>
    Bought,

    Sold,
}

/// <summary><c>Price</c> is in toman.</summary>
public sealed record CinemaSeatDto(int Row, int Number, CinemaSeatState State, int Price);

/// <summary>
/// The hall as one visitor sees it, row by row. <c>HoldSecondsLeft</c> says how long until the first of their holds ends;
/// <see langword="null"/> when they hold none. A duration, not a time: the clock of the visitor's device may be wrong.
/// </summary>
public sealed record CinemaHallDto(IReadOnlyList<CinemaSeatDto> Seats, int? HoldSecondsLeft, int MaxSeats);

public sealed record CinemaPurchaseRequest(IReadOnlyList<SeatPlace> Seats);

/// <summary><c>Total</c> is in toman, added up by the API: a price that comes from a browser is only a wish.</summary>
public sealed record CinemaPurchaseDto(IReadOnlyList<SeatPlace> Seats, int Total);
