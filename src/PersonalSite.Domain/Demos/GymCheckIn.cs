namespace PersonalSite.Domain.Demos;

/// <summary>
/// One visit of a member, with the locker they got; without <see cref="CheckedOutAt"/> they are in the gym right now. The
/// database allows one such open visit per member and one per locker, so two people can never hold the same key.
/// </summary>
public sealed class GymCheckIn
{
    public GymCheckIn(int memberNumber, int lockerNumber, DateTimeOffset checkedInAt, DateTimeOffset? checkedOutAt = null)
    {
        MemberNumber = memberNumber;
        LockerNumber = lockerNumber;
        CheckedInAt = checkedInAt;
        CheckedOutAt = checkedOutAt;
    }

    public Guid Id { get; private init; } = Guid.CreateVersion7();

    public int MemberNumber { get; private set; }

    public int LockerNumber { get; private set; }

    public DateTimeOffset CheckedInAt { get; private set; }

    /// <summary>A visit that is over stays, for the chart of who came and went, until the next reset.</summary>
    public DateTimeOffset? CheckedOutAt { get; private set; }
}
