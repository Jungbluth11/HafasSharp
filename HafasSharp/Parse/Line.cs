using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace HafasSharp.Parse;

/// <summary>Parses line details from a HAFAS product record.</summary>
public static class Line
{
    /// <summary>Returns the built-in <c>Models.Line</c> model for this operation.</summary>
    public static Models.Line? Parse(JsonObject? raw, HafasProfile? profile = null, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result = ParseJson(raw, profile);

        return result?.Deserialize<Models.Line>(StructResult.Options);
    }

    /// <summary>Parses line details from a HAFAS product record.</summary>
    /// <param name="raw">The provider product record, if present.</param>
    /// <param name="profile">The optional profile used to map products and normalize line details.</param>
    /// <returns>The parsed line, or <see langword="null" /> when the input is absent.</returns>
    public static JsonObject? ParseJson(JsonObject? raw, HafasProfile? profile = null)
    {
        if (raw is null)
        {
            return null;
        }

        JsonObject? productContext = raw["prodCtx"] as JsonObject;
        string? name = FirstTruthy(raw["line"], raw["addName"], raw["name"]);
        string? rawId = productContext?["lineId"]?.GetValue<string>()?.Trim();
        string? id = Slug(rawId) ?? Slug(name);
        JsonNode? tripNumber = productContext?["num"];

        JsonObject result = new()
        {
            ["type"] = "line",
            ["id"] = id,
            ["name"] = name,
            ["public"] = true,
            ["fahrtNr"] = JsonTruthiness.IsTruthy(tripNumber) ? tripNumber?.DeepClone() : null
        };

        if (productContext?["admin"] is JsonValue admin && admin.TryGetValue(out string? adminCode))
        {
            result["adminCode"] = adminCode;
        }

        if (productContext?["catOut"] is JsonValue category && category.TryGetValue(out string? productName) &&
            !string.IsNullOrWhiteSpace(productName))
        {
            result["productName"] = productName.Trim();
        }

        if (raw["operator"] is JsonNode op && JsonTruthiness.IsTruthy(op))
        {
            result["operator"] = op.DeepClone();
        }

        if (raw.ContainsKey("cls") && profile is not null)
        {
            HafasProduct? product = int.TryParse(raw["cls"]?.ToString(), out int classMask)
                ? profile.Products.FirstOrDefault(candidate => candidate.Bitmasks.Contains(classMask))
                : null;

            result["mode"] = product?.Mode;
            result["product"] = product?.Id;
        }

        if (profile?.IsDbProfile == true)
        {
            if (raw["nameS"] is JsonNode shortName && JsonTruthiness.IsTruthy(shortName) &&
                raw["product"]?.ToString() is "bus" or "tram" or "ferry")
            {
                result["name"] = shortName.DeepClone();
            }

            if (raw["addName"] is JsonNode additionalName && JsonTruthiness.IsTruthy(additionalName))
            {
                result["additionalName"] = result["name"]?.DeepClone();
                result["name"] = additionalName.DeepClone();
            }
        }

        if (profile?.ProviderName == "vbb" && raw["name"] is JsonValue publicName)
        {
            result["name"] = Regex.Replace(publicName.ToString(), "^(bus|tram)\\s+", "", RegexOptions.IgnoreCase);
        }

        if (profile?.ProviderName == "sncb" && result["name"] is JsonValue sncbName &&
            result["fahrtNr"] is JsonValue tripNumberValue && Regex.IsMatch(sncbName.ToString(), "s\\d", RegexOptions.IgnoreCase))
        {
            string lineName = sncbName.ToString();
            string number = tripNumberValue.ToString() ?? string.Empty;
            int index = lineName.IndexOf(number, StringComparison.Ordinal);

            if (index > 0 && char.IsWhiteSpace(lineName[index - 1]) && index + number.Length == lineName.Length)
            {
                result["name"] = lineName[..(index - 1)];
            }
        }

        return result;
    }

    private static string? FirstTruthy(params JsonNode?[] values)
    {
        return values.FirstOrDefault(JsonTruthiness.IsTruthy)?.ToString();
    }

    private static string? Slug(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        char[] chars = value.Trim().ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
        string slug = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));

        return slug.Length == 0 ? null : slug;
    }
}