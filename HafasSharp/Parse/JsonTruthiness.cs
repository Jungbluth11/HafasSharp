using System.Globalization;
using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

internal static class JsonTruthiness
{
    public static bool IsBooleanFalse(JsonNode? value)
    {
        return value is JsonValue jsonValue && jsonValue.TryGetValue<bool>(out bool boolean) && !boolean;
    }

    public static bool IsTruthy(JsonNode? value)
    {
        if (value is null)
        {
            return false;
        }

        if (value is not JsonValue jsonValue)
        {
            return true;
        }

        if (jsonValue.TryGetValue<bool>(out bool boolean))
        {
            return boolean;
        }

        if (jsonValue.TryGetValue<string>(out string? text))
        {
            return !string.IsNullOrEmpty(text);
        }

        return !double.TryParse(value.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ||
               number != 0;
    }
}