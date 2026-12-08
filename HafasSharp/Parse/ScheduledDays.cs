using System.Globalization;

namespace HafasSharp.Parse;

/// <summary>Decodes a timetable bitmap into dates and service availability.</summary>
public static class ScheduledDays
{
    /// <summary>Decodes one service day per bit, starting with the first timetable date.</summary>
    /// <param name="bitmapHex">The hexadecimal service bitmap.</param>
    /// <param name="firstDate">The date corresponding to the first bit.</param>
    /// <param name="lastDate">The end date supplied with the timetable metadata. It must be present to decode the bitmap.</param>
    /// <returns>Service availability keyed by <c>yyyy-MM-dd</c> date, or <see langword="null"/> if any input is missing.</returns>
    public static IReadOnlyDictionary<string, bool>? Parse(string? bitmapHex, string? firstDate, string? lastDate)
    {
        if (string.IsNullOrEmpty(bitmapHex) || string.IsNullOrEmpty(firstDate) || string.IsNullOrEmpty(lastDate))
        {
            return null;
        }

        byte[] bitmap = ParseHexBuffer(bitmapHex);
        DateOnly first = ParseDate(firstDate);
        int count = bitmap.Length * 8;
        Dictionary<string, bool> result = new(count, StringComparer.Ordinal);

        for (int day = 0; day < count; day++)
        {
            int byteIndex = day / 8;
            bool active = byteIndex < bitmap.Length && (bitmap[byteIndex] & (1 << (7 - day % 8))) != 0;
            result[first.AddDays(day).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)] = active;
        }

        return result;
    }

    private static DateOnly ParseDate(string value)
    {
        if (!DateOnly.TryParseExact(value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date) &&
            !DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            throw new FormatException($"Invalid HAFAS date: {value}");
        }

        return date;
    }

    // Node's Buffer.from(value, "hex") stops at the first invalid or incomplete byte.
    private static byte[] ParseHexBuffer(string value)
    {
        List<byte> bytes = new(value.Length / 2);

        for (int index = 0; index + 1 < value.Length; index += 2)
        {
            if (!byte.TryParse(value.AsSpan(index, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte item))
            {
                break;
            }

            bytes.Add(item);
        }

        return bytes.ToArray();
    }
}