namespace PersonalSite.Domain.Demos;

public enum CinemaSeatStatus
{
    Free,

    /// <summary>Picked by a visitor who has not bought it yet. Counts only until <see cref="CinemaSeat.HeldUntil"/>.</summary>
    Held,

    Sold,
}
