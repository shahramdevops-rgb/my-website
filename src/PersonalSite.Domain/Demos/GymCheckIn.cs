namespace PersonalSite.Domain.Demos;

/// <summary>
/// A member who is in the gym right now, with the locker they got. The database allows one check-in per member and one
/// per locker, so two people can never hold the same key.
/// </summary>
public sealed class GymCheckIn
{
    public GymCheckIn(int memberNumber, int lockerNumber, DateTimeOffset checkedInAt)
    {
        MemberNumber = memberNumber;
        LockerNumber = lockerNumber;
        CheckedInAt = checkedInAt;
    }

    public Guid Id { get; private init; } = Guid.CreateVersion7();

    public int MemberNumber { get; private set; }

    public int LockerNumber { get; private set; }

    public DateTimeOffset CheckedInAt { get; private set; }
}
