using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalSite.Domain.Demos;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Infrastructure.Persistence.Configurations;

/// <summary>
/// The live demos' tables, in a PostgreSQL schema of their own (ADR-027, architecture.md §4): sandbox data that anybody
/// may change and every night throws away. No foreign key crosses the border to the site's real tables.
/// </summary>
internal static class DemoSchema
{
    public const string Name = "demo";
}

internal sealed class DemoSandboxConfiguration : IEntityTypeConfiguration<DemoSandbox>
{
    public void Configure(EntityTypeBuilder<DemoSandbox> builder)
    {
        builder.ToTable("sandboxes", DemoSchema.Name);
        builder.HasKey(sandbox => sandbox.Key);
        builder.Property(sandbox => sandbox.Key).HasConversion<string>().HasMaxLength(20);

        // One row per demo comes with the migration, never reset yet: a reset claims its demo with an UPDATE, which needs
        // a row to lock. The rows of the demos themselves are not seeded here; the first reset brings them.
        builder.HasData(Enum.GetValues<DemoKey>().Select(key => new { Key = key }));
    }
}

internal sealed class CinemaSeatConfiguration : IEntityTypeConfiguration<CinemaSeat>
{
    public void Configure(EntityTypeBuilder<CinemaSeat> builder)
    {
        // Held means: by somebody, until some time. The domain sees to it; this catches a bug or a hand-written UPDATE.
        builder.ToTable("cinema_seats", DemoSchema.Name, table => table.HasCheckConstraint(
            "ck_cinema_seats_held",
            "(status = 'Held') = (held_until IS NOT NULL) AND (status <> 'Held' OR visitor_id IS NOT NULL)"));
        builder.HasKey(seat => new { seat.Row, seat.Number });
        builder.Property(seat => seat.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(seat => seat.VisitorId).HasMaxLength(CinemaSeat.VisitorIdMaxLength);
    }
}

internal sealed class GymMemberConfiguration : IEntityTypeConfiguration<GymMember>
{
    public void Configure(EntityTypeBuilder<GymMember> builder)
    {
        builder.ToTable("gym_members", DemoSchema.Name);
        builder.HasKey(member => member.Number);
        builder.Property(member => member.Number).ValueGeneratedNever();
        builder.Property(member => member.NameFa).HasMaxLength(GymMember.NameMaxLength);
        builder.Property(member => member.NameEn).HasMaxLength(GymMember.NameMaxLength);
    }
}

internal sealed class GymLockerConfiguration : IEntityTypeConfiguration<GymLocker>
{
    public void Configure(EntityTypeBuilder<GymLocker> builder)
    {
        builder.ToTable("gym_lockers", DemoSchema.Name);
        builder.HasKey(locker => locker.Number);
        builder.Property(locker => locker.Number).ValueGeneratedNever();
    }
}

internal sealed class GymCheckInConfiguration : IEntityTypeConfiguration<GymCheckIn>
{
    private const string _isInside = "checked_out_at IS NULL";

    public void Configure(EntityTypeBuilder<GymCheckIn> builder)
    {
        builder.ToTable("gym_checkins", DemoSchema.Name);
        builder.Property(checkIn => checkIn.Id).ValueGeneratedNever();

        builder.HasOne<GymMember>().WithMany().HasForeignKey(checkIn => checkIn.MemberNumber).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<GymLocker>().WithMany().HasForeignKey(checkIn => checkIn.LockerNumber).OnDelete(DeleteBehavior.Restrict);

        // A member is inside once, a locker is given once: two visitors who assign the last locker at the same moment can't
        // both succeed, whatever the code above does. Partial indexes: a visit that is over is not in them, so the same
        // member and locker may meet again.
        builder.HasIndex(checkIn => checkIn.MemberNumber).IsUnique().HasFilter(_isInside);
        builder.HasIndex(checkIn => checkIn.LockerNumber).IsUnique().HasFilter(_isInside);

        // "The latest arrivals" and "the latest departures", for every picture of the gym (GymService).
        builder.HasIndex(checkIn => checkIn.CheckedInAt);
        builder.HasIndex(checkIn => checkIn.CheckedOutAt);
    }
}
