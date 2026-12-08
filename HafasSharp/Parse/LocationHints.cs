using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

internal static class LocationHints
{
    public static void AddTo(JsonObject location, JsonObject raw)
    {
        JsonArray hints = new();

        if (raw["hints"] is JsonArray sourceHints)
        {
            foreach (JsonNode? hint in sourceHints)
            {
                if (hint is not null)
                {
                    hints.Add(hint.DeepClone());
                }
            }
        }

        if (raw["remarkRefs"] is JsonArray remarkReferences)
        {
            foreach (JsonObject reference in remarkReferences.OfType<JsonObject>())
            {
                if (reference["hint"] is not JsonObject hint || reference["tagL"] is not JsonArray tags ||
                    !tags.Any(tag =>
                        tag?.ToString() == "RES_LOC" ||
                        tag?.ToString()?.StartsWith("RES_LOC_", StringComparison.Ordinal) == true))
                {
                    continue;
                }

                hints.Add(hint.DeepClone());
            }
        }

        string? dhid = hints.OfType<JsonObject>().FirstOrDefault(hint => hint["type"]?.ToString() == "stop-dhid")?["text"]
            ?.ToString();

        string? authority =
            hints.OfType<JsonObject>().FirstOrDefault(hint => hint["type"]?.ToString() == "transit-authority")?["text"]
                ?.ToString();

        if (!string.IsNullOrWhiteSpace(authority))
        {
            location["transitAuthority"] = authority;
        }

        if (!string.IsNullOrWhiteSpace(dhid))
        {
            EnsureLocationIds(location)["dhid"] = dhid;
        }

        foreach (string? value in hints.OfType<JsonObject>()
                     .Where(hint => hint["type"]?.ToString() == "foreign-id")
                     .Select(hint => hint["text"]?.ToString())
                     .Where(text => !string.IsNullOrWhiteSpace(text) && text.Contains(':')))
        {
            int separator = value!.IndexOf(':');
            string source = value[..separator];

            if (source.Length == 0 || source == "NULL")
            {
                continue;
            }

            EnsureLocationIds(location)[source] = value[(separator + 1)..];
        }
    }

    private static JsonObject EnsureLocationIds(JsonObject location)
    {
        if (location["ids"] is JsonObject ids)
        {
            return ids;
        }

        ids = new();
        location["ids"] = ids;

        return ids;
    }
}