using PersonalSite.Domain.Common;

namespace PersonalSite.Domain.Demos;

/// <summary>
/// An invented member of the gym demo, never a real one (ADR-027). The demo is one sandbox for both languages, so a
/// member carries the name in both, unlike content, which has a row per language.
/// </summary>
public sealed class GymMember
{
    public const int NameMaxLength = 60;

    public GymMember(int number, string nameFa, string nameEn)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        Number = number;
        NameFa = Guard.Text(nameFa, NameMaxLength);
        NameEn = Guard.Text(nameEn, NameMaxLength);
    }

    /// <summary>The membership number, as on a member's card.</summary>
    public int Number { get; private set; }

    public string NameFa { get; private set; }

    public string NameEn { get; private set; }
}
