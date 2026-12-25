using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Domain.Demos;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Application.Demos;

/// <summary>
/// The demos' starting state. Always the same, so every visitor after a reset sees the hall and the gym as they are
/// drawn here. Everything is invented (ADR-027).
/// </summary>
internal static class DemoSeeder
{
    /// <summary>Fewer than there are members, so the gym can really be full.</summary>
    public const int GymLockerCount = 15;

    // The hall from above, the screen at the top: '#' is sold, '.' is free. Pairs and groups in the middle rows, like a
    // real evening, with enough room left to pick seats side by side.
    private static readonly string[] _hall =
    [
        "............",
        "............",
        ".....##.....",
        "...##..##...",
        "..###.####..",
        "...####.##..",
        "..##..###...",
        "....##......",
    ];

    // First name and an initial: nobody real can be recognized in them.
    private static readonly (string Fa, string En)[] _members =
    [
        ("سارا م.", "Sara M."),
        ("علی ر.", "Ali R."),
        ("نگار ک.", "Negar K."),
        ("رضا ت.", "Reza T."),
        ("مینا ص.", "Mina S."),
        ("امید ن.", "Omid N."),
        ("لیلا ف.", "Leila F."),
        ("کاوه ب.", "Kaveh B."),
        ("شیدا ج.", "Sheida J."),
        ("آرش د.", "Arash D."),
        ("پریسا ه.", "Parisa H."),
        ("بابک ش.", "Babak S."),
        ("نازنین ع.", "Nazanin A."),
        ("سینا گ.", "Sina G."),
        ("الهام و.", "Elham V."),
        ("فرهاد ق.", "Farhad G."),
        ("یاسمن ز.", "Yasaman Z."),
        ("مانی پ.", "Mani P."),
        ("هانیه خ.", "Hanieh K."),
        ("نیما ی.", "Nima Y."),
    ];

    // The visits so far: member, locker, minutes since they came and since they left (null: still inside).
    private static readonly (int Member, int Locker, int CameAgo, int? LeftAgo)[] _visits =
    [
        (3, 1, 150, 83),
        (11, 8, 146, 58),
        (14, 3, 139, 70),
        (20, 9, 127, 35),
        (6, 14, 118, 31),
        (2, 4, 95, null),
        (5, 11, 80, null),
        (7, 12, 78, null),
        (17, 2, 66, 12),
        (9, 6, 52, null),
        (12, 7, 41, null),
        (16, 13, 24, null),
        (19, 10, 6, null),
    ];

    /// <summary>Empties one demo's tables and fills them again. The caller owns the transaction around it.</summary>
    public static async Task RefillAsync(IDemoDbContext db, DemoKey key, DateTimeOffset now, CancellationToken ct)
    {
        switch (key)
        {
            case DemoKey.Cinema:
                await db.CinemaSeats.ExecuteDeleteAsync(ct);
                db.CinemaSeats.AddRange(Seats());
                break;

            case DemoKey.Gym:
                // Check-ins first: they point at the other two.
                await db.GymCheckIns.ExecuteDeleteAsync(ct);
                await db.GymMembers.ExecuteDeleteAsync(ct);
                await db.GymLockers.ExecuteDeleteAsync(ct);
                db.GymMembers.AddRange(_members.Select((name, index) => new GymMember(index + 1, name.Fa, name.En)));
                db.GymLockers.AddRange(Enumerable.Range(1, GymLockerCount).Select(number => new GymLocker(number)));
                db.GymCheckIns.AddRange(_visits.Select(visit => new GymCheckIn(
                    visit.Member, visit.Locker, now.AddMinutes(-visit.CameAgo), visit.LeftAgo is { } left ? now.AddMinutes(-left) : null)));
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(key), key, "This demo has no starting state.");
        }

        await db.SaveChangesAsync(ct);
    }

    private static IEnumerable<CinemaSeat> Seats() =>
        _hall.SelectMany((seats, row) => seats.Select((seat, number) =>
            new CinemaSeat(row + 1, number + 1, seat == '#' ? CinemaSeatStatus.Sold : CinemaSeatStatus.Free)));
}
