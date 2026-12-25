namespace PersonalSite.Application.Demos;

/// <summary>
/// The whole gym demo at one moment, the same for every visitor: everybody works at the same front desk.
/// <c>Movements</c> are the latest arrivals and departures, oldest first. Of two pictures the one with the later
/// <c>TakenAt</c> is the one to show.
/// </summary>
public sealed record GymDto(
    DateTimeOffset TakenAt,
    IReadOnlyList<GymMemberDto> Members,
    IReadOnlyList<GymLockerDto> Lockers,
    IReadOnlyList<GymMovementDto> Movements);

/// <summary>An invented member; the demo is one sandbox for both languages, so the name comes in both.</summary>
public sealed record GymMemberDto(int Number, string NameFa, string NameEn);

/// <summary><c>Visit</c> says who has the key; <see langword="null"/> when the locker is free.</summary>
public sealed record GymLockerDto(int Number, GymVisitDto? Visit);

/// <summary><c>Id</c> names this one visit: the member's next one, or the locker's next guest, has another.</summary>
public sealed record GymVisitDto(Guid Id, int MemberNumber);

public enum GymMovementKind
{
    In,
    Out,
}

/// <summary><c>Inside</c> is how many members were in the gym right after it.</summary>
public sealed record GymMovementDto(
    Guid VisitId, GymMovementKind Kind, int MemberNumber, int LockerNumber, DateTimeOffset At, int Inside);

public sealed record GymCheckInRequest(int MemberNumber, int LockerNumber);
