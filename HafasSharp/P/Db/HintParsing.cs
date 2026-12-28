using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;
using HafasSharp.Parse;

namespace HafasSharp.P.Db;

/// <summary>Parses provider-specific DB hints.</summary>
public static class HintParsing
{
    private static readonly IReadOnlyDictionary<string, (string Code, string Summary)> Codes =
        new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["fb"] = ("bicycle-conveyance", "bicycles conveyed"),
            ["fr"] = ("bicycle-conveyance-reservation", "bicycles conveyed, subject to reservation"),
            ["nf"] = ("no-bicycle-conveyance", "bicycles not conveyed"),
            ["k2"] = ("2nd-class-only", "2. class only"),
            ["eh"] = ("boarding-ramp", "vehicle-mounted boarding ramp available"),
            ["ro"] = ("wheelchairs-space", "space for wheelchairs"),
            ["oa"] = ("wheelchairs-space-reservation", "space for wheelchairs, subject to reservation"),
            ["wv"] = ("wifi", "WiFi available"),
            ["wi"] = ("wifi", "WiFi available"),
            ["sn"] = ("snacks", "snacks available for purchase"),
            ["mb"] = ("snacks", "snacks available for purchase"),
            ["mp"] = ("snacks", "snacks available for purchase at the seat"),
            ["bf"] = ("barrier-free", "barrier-free"),
            ["rg"] = ("barrier-free-vehicle", "barrier-free vehicle"),
            ["bt"] = ("on-board-bistro", "Bordbistro available"),
            ["br"] = ("on-board-restaurant", "Bordrestaurant available"),
            ["ki"] = ("childrens-area", "children's area available"),
            ["kk"] = ("parents-childrens-compartment", "parent-and-children compartment available"),
            ["kr"] = ("kids-service", "DB Kids Service available"),
            ["ls"] = ("power-sockets", "power sockets available"),
            ["ev"] = ("replacement-service", "replacement service"),
            ["kl"] = ("air-conditioned", "air-conditioned vehicle"),
            ["r0"] = ("upward-escalator", "upward escalator"),
            ["au"] = ("elevator", "elevator available"),
            ["ck"] = ("komfort-checkin", "Komfort-Checkin available"),
            ["it"] = ("ice-sprinter", "ICE Sprinter service"),
            ["rp"] = ("compulsory-reservation", "compulsory seat reservation"),
            ["rm"] = ("optional-reservation", "optional seat reservation"),
            ["scl"] = ("all-2nd-class-seats-reserved", "all 2nd-class seats reserved"),
            ["acl"] = ("all-seats-reserved", "all seats reserved"),
            ["sk"] = ("oversize-luggage-forbidden", "oversize luggage not allowed"),
            ["hu"] = ("animals-forbidden", "animals not allowed, except guide dogs"),
            ["ik"] = ("baby-cot-required", "baby cot/child seat required"),
            ["ee"] = ("on-board-entertainment", "on-board entertainment available"),
            ["toilet"] = ("toilet", "toilet available"),
            ["oc"] = ("wheelchair-accessible-toilet", "wheelchair-accessible toilet available"),
            ["iz"] = ("intercity-2", "Intercity 2")
        };

    private static readonly IReadOnlyDictionary<string, string> StatusCodes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["journey cancelled"] = "journey-cancelled",
            ["stop cancelled"] = "stop-cancelled",
            ["signal failure"] = "signal-failure",
            ["signalstörung"] = "signal-failure",
            ["additional stop"] = "additional-stopover",
            ["platform change"] = "changed platform"
        };

    /// <summary>Returns the built-in <c>Remark</c> model for this operation.</summary>
    public static Remark? Parse(JsonObject raw, JsonObject? parsed = null, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result = ParseJson(raw, parsed);

        return result?.Deserialize<Remark>(StructResult.Options);
    }

    /// <summary>Recognizes DB-specific hint codes and preserves the existing parse result for other codes.</summary>
    /// <param name="raw">The raw HAFAS record.</param>
    /// <param name="parsed">The result from the common hint parser, if available.</param>
    /// <returns>The parsed hint, if available.</returns>
    public static JsonObject? ParseJson(JsonObject raw, JsonObject? parsed = null)
    {
        ArgumentNullException.ThrowIfNull(raw);
        string? text = raw["txtN"]?.ToString();

        if (raw["type"]?.ToString() == "K")
        {
            return new() {["type"] = "hint", ["text"] = text};
        }

        if (raw["type"]?.ToString() == "A" &&
            Codes.TryGetValue(raw["code"]?.ToString()?.Trim() ?? "", out (string Code, string Summary) hint))
        {
            return new() {["type"] = "hint", ["code"] = hint.Code, ["summary"] = hint.Summary, ["text"] = text};
        }

        parsed ??= Hint.ParseJson(raw);

        if (parsed is null || string.IsNullOrWhiteSpace(text))
        {
            return parsed;
        }

        string normalized = text.Trim().ToLowerInvariant().Trim(' ', '(', ')');

        if (StatusCodes.TryGetValue(normalized, out string? code))
        {
            parsed["code"] = code;
        }

        return parsed;
    }
}