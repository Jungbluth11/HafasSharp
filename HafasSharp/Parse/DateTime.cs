using System.Globalization;

namespace HafasSharp.Parse;

/// <summary>Converts HAFAS service dates and times to absolute timestamps.</summary>
public static class DateTimeParser
{
    /// <summary>Parses HAFAS date and time fields, including a day offset before the six clock digits.</summary>
    /// <param name="date">The service date in <c>yyyyMMdd</c> format.</param>
    /// <param name="time">The <c>HHmmss</c> clock time, optionally prefixed with a day offset.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="offsetMinutes">An explicit UTC offset in minutes, which takes precedence over the time zone.</param>
    /// <returns>The local service time with its UTC offset.</returns>
    public static DateTimeOffset Parse(string date, string time, TimeZoneInfo? timeZone = null, int? offsetMinutes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(date);
        ArgumentException.ThrowIfNullOrWhiteSpace(time);
        int dayOffset = 0;

        if (time.Length > 6)
        {
            _ = int.TryParse(time[..^6], NumberStyles.Integer, CultureInfo.InvariantCulture, out dayOffset);
        }

        string timePart = time[^6..];

        if (date.Length < 8 ||
            !DateTime.TryParseExact(date[^8..], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None,
                out DateTime day) ||
            !TimeOnly.TryParseExact(timePart, "HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly clock))
        {
            throw new FormatException($"Invalid HAFAS date/time: {date} {time}");
        }

        DateTime local = day.AddDays(Math.Max(dayOffset, 0)).Add(clock.ToTimeSpan());

        if (offsetMinutes.HasValue)
        {
            return new(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeSpan.FromMinutes(offsetMinutes.Value));
        }

        TimeZoneInfo zone = timeZone ?? TimeZoneInfo.Utc;

        if (zone.IsInvalidTime(local))
        {
            local = local.AddHours(1);
        }

        if (zone.IsAmbiguousTime(local))
        {
            return new(local, zone.GetAmbiguousTimeOffsets(local).Max());
        }

        return new(local, zone.GetUtcOffset(local));
    }

    /// <summary>Converts HAFAS date and time fields to Unix milliseconds.</summary>
    /// <param name="date">The service date in <c>yyyyMMdd</c> format.</param>
    /// <param name="time">The <c>HHmmss</c> clock time, optionally prefixed with a day offset.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="offsetMinutes">An explicit UTC offset in minutes, which takes precedence over the time zone.</param>
    /// <returns>Milliseconds since the Unix epoch.</returns>
    public static long ParseUnixMilliseconds(string date, string time, TimeZoneInfo? timeZone = null,
        int? offsetMinutes = null)
    {
        return Parse(date, time, timeZone, offsetMinutes).ToUnixTimeMilliseconds();
    }
}