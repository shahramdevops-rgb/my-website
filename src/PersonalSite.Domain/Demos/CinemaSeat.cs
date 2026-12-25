namespace PersonalSite.Domain.Demos;

/// <summary>
/// A seat of the cinema demo's one hall (P6-T11). Its place is its identity: row 3, number 5 is the same seat after every
/// reset, so no generated id is needed. The methods assume that nobody else changes the seat at the same moment: the
/// caller has locked its row.
/// </summary>
public sealed class CinemaSeat
{
    public const int VisitorIdMaxLength = 32;

    public CinemaSeat(int row, int number, CinemaSeatStatus status)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(row);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        Row = row;
        Number = number;
        Status = status;
    }

    /// <summary>1 is the row nearest to the screen.</summary>
    public int Row { get; private set; }

    public int Number { get; private set; }

    public CinemaSeatStatus Status { get; private set; }

    /// <summary>
    /// The demo visitor who holds or bought it; <see langword="null"/> for the seats sold in the starting state. It is that
    /// visitor's key to the seat, so it never leaves the API.
    /// </summary>
    public string? VisitorId { get; private set; }

    /// <summary>When a hold ends by itself. No job frees the seat then: from that moment on it simply counts as free.</summary>
    public DateTimeOffset? HeldUntil { get; private set; }

    /// <summary>In toman; an invented price list: the back rows see best.</summary>
    public int Price => Row switch
    {
        <= 2 => 80_000,
        <= 6 => 120_000,
        _ => 150_000,
    };

    public bool IsHeld(DateTimeOffset now) => Status == CinemaSeatStatus.Held && HeldUntil > now;

    public bool IsHeldBy(string visitorId, DateTimeOffset now) => IsHeld(now) && VisitorId == visitorId;

    /// <summary>Whether this visitor may hold or buy it: nobody has it, or they hold it themselves.</summary>
    public bool IsAvailableTo(string visitorId, DateTimeOffset now) =>
        Status != CinemaSeatStatus.Sold && (!IsHeld(now) || VisitorId == visitorId);

    public void Hold(string visitorId, DateTimeOffset now, TimeSpan duration)
    {
        ThrowIfNotAvailable(visitorId, now);
        Status = CinemaSeatStatus.Held;
        VisitorId = visitorId;
        HeldUntil = now + duration;
    }

    public void Buy(string visitorId, DateTimeOffset now)
    {
        ThrowIfNotAvailable(visitorId, now);
        Status = CinemaSeatStatus.Sold;
        VisitorId = visitorId;
        HeldUntil = null;
    }

    /// <summary>Ends this visitor's hold. Anybody else's seat stays as it is, also one they just bought.</summary>
    public void Release(string visitorId)
    {
        if (Status != CinemaSeatStatus.Held || VisitorId != visitorId)
        {
            return;
        }

        Status = CinemaSeatStatus.Free;
        VisitorId = null;
        HeldUntil = null;
    }

    private void ThrowIfNotAvailable(string visitorId, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(visitorId);
        if (!IsAvailableTo(visitorId, now))
        {
            throw new InvalidOperationException($"Seat {Row}/{Number} is taken; the caller must check first.");
        }
    }
}
