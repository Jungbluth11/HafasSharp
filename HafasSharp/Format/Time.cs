namespace HafasSharp.Format;

/// <summary>Formats the local time as <c>HHmmss</c>.</summary>
public static class Time
{
    /// <summary>Formats the local time as <c>HHmmss</c>.</summary>
    /// <param name="value">The instant to convert.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <returns>The time string in the selected time zone.</returns>
    public static string Format(DateTimeOffset value, TimeZoneInfo? timeZone = null)
    {
        return RequestFormatting.FormatTime(value, timeZone);
    }
}