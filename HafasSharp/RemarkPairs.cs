using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp;

internal static class RemarkPairs
{
    internal static (Remark Remark, RemarkReference Reference)[] Convert(JsonArray pairs)
    {
        (Remark, RemarkReference)[] results = new (Remark, RemarkReference)[pairs.Count];

        for (int index = 0; index < pairs.Count; index++)
        {
            JsonArray pair = pairs[index]!.AsArray();

            results[index] = (
                JsonSerializer.Deserialize<Remark>(pair[0], StructResult.Options),
                JsonSerializer.Deserialize<RemarkReference>(pair[1], StructResult.Options));
        }

        return results;
    }
}