using System.Runtime.CompilerServices;

namespace HafasSharp.Lib;

/// <summary>Caches each profile's resolved timezone while allowing unused profiles to be collected.</summary>
public static class LuxonTimezones
{
    private static readonly ConditionalWeakTable<HafasProfile, TimeZoneInfo> Zones = new();

    /// <summary>Resolves and caches the system time zone for a profile.</summary>
    /// <param name="profile">The provider profile.</param>
    /// <returns>The time zone identified by <see cref="HafasProfile.TimeZoneId" />.</returns>
    public static TimeZoneInfo For(HafasProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        return Zones.GetValue(profile, static current => TimeZoneInfo.FindSystemTimeZoneById(current.TimeZoneId));
    }
}