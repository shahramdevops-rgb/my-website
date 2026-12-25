namespace PersonalSite.Domain.Demos;

/// <summary>
/// A seat of the cinema demo's one hall. Its place is its identity: row 3, number 5 is the same seat after every reset,
/// so no generated id is needed. Holding and buying come with the demo itself (P6-T11).
/// </summary>
public sealed class CinemaSeat
{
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
}
