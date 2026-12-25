namespace PersonalSite.Domain.Demos;

/// <summary>A locker of the gym demo. Whether it is taken is not stored here: a <see cref="GymCheckIn"/> says so.</summary>
public sealed class GymLocker
{
    public GymLocker(int number)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        Number = number;
    }

    public int Number { get; private set; }
}
