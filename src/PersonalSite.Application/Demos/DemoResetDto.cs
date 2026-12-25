namespace PersonalSite.Application.Demos;

/// <summary>A demo is back in its starting state, and from when a visitor may reset it again.</summary>
public sealed record DemoResetDto(DateTimeOffset ResetAt, DateTimeOffset NextResetAllowedAt);
