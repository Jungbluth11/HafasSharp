namespace HafasSharp.Parse;

/// <summary>The effective, scheduled, and forecast times of a timetable event.</summary>
/// <param name="When">The effective time, or <see langword="null" /> for a cancelled event.</param>
/// <param name="PlannedWhen">The scheduled time, if available.</param>
/// <param name="PrognosedWhen">The forecast time, if available.</param>
/// <param name="DelaySeconds">The forecast minus scheduled time in seconds, if both are available.</param>
public sealed record JourneyWhen(
    DateTimeOffset? When,
    DateTimeOffset? PlannedWhen,
    DateTimeOffset? PrognosedWhen,
    int? DelaySeconds);

/// <summary>Resolves scheduled and forecast event times and calculates the delay.</summary>
public static class When
{
    /// <summary>Resolves event times and calculates the difference between the forecast and schedule.</summary>
    /// <param name="date">The service date in <c>yyyyMMdd</c> format.</param>
    /// <param name="plannedTime">The scheduled mgate clock time.</param>
    /// <param name="prognosedTime">The forecast mgate clock time.</param>
    /// <param name="timeZoneOffsetMinutes">An optional UTC offset in minutes that overrides the time zone.</param>
    /// <param name="cancelled">Whether the event was cancelled.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <returns>The effective, scheduled, and forecast times and the delay.</returns>
    public static JourneyWhen Parse(string date, string? plannedTime, string? prognosedTime,
        int? timeZoneOffsetMinutes = null, bool cancelled = false, TimeZoneInfo? timeZone = null)
    {
        DateTimeOffset? planned = string.IsNullOrEmpty(plannedTime)
            ? null
            : DateTimeParser.Parse(date, plannedTime, timeZone, timeZoneOffsetMinutes);

        DateTimeOffset? prognosed = string.IsNullOrEmpty(prognosedTime)
            ? null
            : DateTimeParser.Parse(date, prognosedTime, timeZone, timeZoneOffsetMinutes);

        int? delay = planned.HasValue && prognosed.HasValue
            ? (int?)Math.Floor((prognosed.Value - planned.Value).TotalSeconds + 0.5d)
            : null;

        return new(cancelled ? null : prognosed ?? planned, planned, prognosed, delay);
    }
}