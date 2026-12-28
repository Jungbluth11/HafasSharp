using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Parse;

/// <summary>Resolves and applies remarks referenced by service records.</summary>
public static class FindRemarks
{
    /// <summary>Assigns each remark to the full leg or to the stopovers covered by its location references.</summary>
    /// <param name="leg">The parsed leg to update.</param>
    /// <param name="references">References with resolved hint or warning objects.</param>
    public static void ApplyToLeg(JsonObject leg, JsonArray? references)
    {
        ArgumentNullException.ThrowIfNull(leg);
        JsonArray parsed = ParseJson(references);

        if (parsed.Count == 0)
        {
            return;
        }

        JsonArray? stopovers = leg["stopovers"] as JsonArray;

        if (stopovers is null || stopovers.Count == 0)
        {
            AppendRemarks(leg, parsed.Select(pair => pair?[0]));

            return;
        }

        foreach (JsonArray pair in parsed.OfType<JsonArray>())
        {
            if (pair.Count < 2 || pair[0] is not JsonObject remark || pair[1] is not JsonObject reference)
            {
                continue;
            }

            JsonObject? fromLocation = reference["fromLocation"] as JsonObject;
            JsonObject? toLocation = reference["toLocation"] as JsonObject;
            int firstIndex = fromLocation is null ? 0 : FindStopover(stopovers, fromLocation);
            int lastIndex = toLocation is null ? stopovers.Count - 1 : FindStopover(stopovers, toLocation);

            if (firstIndex < 0 || lastIndex < firstIndex)
            {
                continue;
            }

            if (firstIndex == 0 && lastIndex == stopovers.Count - 1)
            {
                AppendRemarks(leg, new[] {remark});

                continue;
            }

            for (int index = firstIndex; index <= lastIndex; index++)
            {
                if (stopovers[index] is JsonObject stopover)
                {
                    AppendRemarks(stopover, new[] {remark});
                }
            }
        }
    }

    /// <summary>Returns typed remarks and their associated references.</summary>
    public static (Remark Remark, RemarkReference Reference)[] Parse(JsonArray? references,
        ResultFormat format = ResultFormat.Struct)
    {
        return RemarkPairs.Convert(ParseJson(references));
    }

    /// <summary>Collects remarks and retains the reference that supplied each one.</summary>
    /// <param name="references">References with resolved hint or warning objects.</param>
    /// <returns>An array of <c>[remark, reference]</c> pairs.</returns>
    public static JsonArray ParseJson(JsonArray? references)
    {
        JsonArray results = new();

        if (references is null)
        {
            return results;
        }

        foreach (JsonObject reference in references.OfType<JsonObject>())
        {
            foreach (string key in new[] {"warning", "hint"})
            {
                if (reference[key] is not JsonObject remark)
                {
                    continue;
                }

                results.Add(new JsonArray(remark.DeepClone(), reference.DeepClone()));
            }
        }

        return results;
    }

    /// <summary>Returns the resolved remarks.</summary>
    public static Remark[] Parsed(JsonArray? references, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode result = ParsedJson(references);

        return result.Deserialize<Remark[]>(StructResult.Options) ?? [];
    }

    /// <summary>Collects only the remark objects from resolved references.</summary>
    /// <param name="references">References with resolved hint or warning objects.</param>
    /// <returns>An array containing the parsed remarks.</returns>
    public static JsonArray ParsedJson(JsonArray? references)
    {
        JsonArray remarks = new();

        foreach (JsonArray pair in ParseJson(references).OfType<JsonArray>())
        {
            if (pair.Count > 0)
            {
                remarks.Add(pair[0]?.DeepClone());
            }
        }

        return remarks;
    }

    /// <summary>Returns typed remarks and their associated references.</summary>
    public static (Remark Remark, RemarkReference Reference)[] Resolve(JsonArray? references,
        JsonArray? hints, JsonArray? warnings, ResultFormat format = ResultFormat.Struct)
    {
        return RemarkPairs.Convert(ResolveJson(references, hints, warnings));
    }

    /// <summary>Resolves raw remark indices against hint and warning tables.</summary>
    /// <param name="references">Raw indexed remark references.</param>
    /// <param name="hints">The shared indexed hint table.</param>
    /// <param name="warnings">The shared indexed warning table.</param>
    /// <returns>An array of <c>[remark, reference]</c> pairs for resolved references.</returns>
    public static JsonArray ResolveJson(JsonArray? references, JsonArray? hints, JsonArray? warnings)
    {
        JsonArray resolved = new();

        if (references is null)
        {
            return resolved;
        }

        foreach (JsonObject item in references.OfType<JsonObject>())
        {
            string? type = item["type"]?.ToString();
            string indexKey = type == "HIM" ? "himX" : "remX";
            int index = int.TryParse(item[indexKey]?.ToString(), out int parsed) ? parsed : -1;
            JsonArray? source = type == "HIM" ? warnings : type == "REM" ? hints : null;

            if (source is null || index < 0 || index >= source.Count || source[index] is not JsonObject remark)
            {
                continue;
            }

            JsonObject reference = (JsonObject)item.DeepClone();
            reference[type == "HIM" ? "warning" : "hint"] = remark.DeepClone();
            reference.Remove(indexKey);
            reference.Remove("type");
            resolved.Add(reference);
        }

        return ParseJson(resolved);
    }

    private static void AppendRemarks(JsonObject target, IEnumerable<JsonNode?> remarks)
    {
        JsonArray? destination = target["remarks"] as JsonArray;

        if (destination is null)
        {
            destination = new();
            target["remarks"] = destination;
        }

        foreach (JsonNode? remark in remarks)
        {
            if (remark is not null)
            {
                destination.Add(remark.DeepClone());
            }
        }
    }

    private static int FindStopover(JsonArray stopovers, JsonObject location)
    {
        for (int index = 0; index < stopovers.Count; index++)
        {
            if (stopovers[index]?["stop"] is JsonObject stop && SameLocation(stop, location))
            {
                return index;
            }
        }

        return -1;
    }

    private static bool SameLocation(JsonObject left, JsonObject right)
    {
        string? leftId = left["id"]?.ToString();
        string? rightId = right["id"]?.ToString();

        if (!string.IsNullOrEmpty(leftId) && !string.IsNullOrEmpty(rightId))
        {
            return string.Equals(leftId, rightId, StringComparison.Ordinal);
        }

        return string.Equals(left.ToJsonString(), right.ToJsonString(), StringComparison.Ordinal);
    }
}