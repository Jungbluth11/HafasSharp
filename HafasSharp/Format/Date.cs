namespace HafasSharp.Format;

/// <summary>Formats the local date as <c>yyyyMMdd</c>.</summary>
public static class Date
{
    /// <summary>Formats the local date as <c>yyyyMMdd</c>.</summary>
    /// <param name="value">The instant to convert.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <returns>The date string in the selected time zone.</returns>
    public static string Format(DateTimeOffset value, TimeZoneInfo? timeZone = null)
    {
        return RequestFormatting.FormatDate(value, timeZone);
    }
}