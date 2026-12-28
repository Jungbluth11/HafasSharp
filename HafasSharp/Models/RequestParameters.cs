using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS RequestParameters data.</summary>
public readonly record struct RequestParameters : IProviderData
{
    /// <summary>Gets the provider's ArrLocL field.</summary>
    public RequestLocation[]? ArrLocL { get; init; }

    /// <summary>Gets the provider's CtxRecon field.</summary>
    public string? CtxRecon { get; init; }

    /// <summary>Gets the provider's Date field.</summary>
    public string? Date { get; init; }

    /// <summary>Gets the provider's DateB field.</summary>
    public string? DateB { get; init; }

    /// <summary>Gets the provider's DateE field.</summary>
    public string? DateE { get; init; }

    /// <summary>Gets the provider's DepLocL field.</summary>
    public RequestLocation[]? DepLocL { get; init; }

    /// <summary>Gets the provider's DirLoc field.</summary>
    public RequestLocation? DirLoc { get; init; }

    /// <summary>Gets the provider's GetPOIs field.</summary>
    public bool? GetPOIs { get; init; }

    /// <summary>Gets the provider's GetPasslist field.</summary>
    public bool? GetPasslist { get; init; }

    /// <summary>Gets the provider's GetPolyline field.</summary>
    public bool? GetPolyline { get; init; }

    /// <summary>Gets the provider's GetStops field.</summary>
    public bool? GetStops { get; init; }

    /// <summary>Gets the provider's GetTariff field.</summary>
    public bool? GetTariff { get; init; }

    /// <summary>Gets the provider's HimFltrL field.</summary>
    public RequestFilter[]? HimFltrL { get; init; }

    /// <summary>Gets the provider's Input field.</summary>
    public JsonElement? Input { get; init; }

    /// <summary>Gets the provider's Jid field.</summary>
    public string? Jid { get; init; }

    /// <summary>Gets the provider's JnyFltrL field.</summary>
    public RequestFilter[]? JnyFltrL { get; init; }

    /// <summary>Gets the provider's Loc field.</summary>
    public RequestLocation? Loc { get; init; }

    /// <summary>Gets the provider's LocFltrL field.</summary>
    public RequestFilter[]? LocFltrL { get; init; }

    /// <summary>Gets the provider's LocL field.</summary>
    public RequestLocation[]? LocL { get; init; }

    /// <summary>Gets the provider's MaxChg field.</summary>
    public int? MaxChg { get; init; }

    /// <summary>Gets the provider's MaxDur field.</summary>
    public int? MaxDur { get; init; }

    /// <summary>Gets the provider's MaxJny field.</summary>
    public int? MaxJny { get; init; }

    /// <summary>Gets the provider's MaxLoc field.</summary>
    public int? MaxLoc { get; init; }

    /// <summary>Gets the provider's MaxNum field.</summary>
    public int? MaxNum { get; init; }

    /// <summary>Gets the provider's MinChgTime field.</summary>
    public int? MinChgTime { get; init; }

    /// <summary>Gets the provider's NumF field.</summary>
    public int? NumF { get; init; }

    /// <summary>Gets the provider's OnlyCR field.</summary>
    public bool? OnlyCR { get; init; }

    /// <summary>Gets the provider's OnlyRT field.</summary>
    public bool? OnlyRT { get; init; }

    /// <summary>Gets the provider's OutDate field.</summary>
    public string? OutDate { get; init; }

    /// <summary>Gets the provider's OutFrwd field.</summary>
    public bool? OutFrwd { get; init; }

    /// <summary>Gets the provider's OutTime field.</summary>
    public string? OutTime { get; init; }

    /// <summary>Gets the provider's PerSize field.</summary>
    public int? PerSize { get; init; }

    /// <summary>Gets the provider's PerStep field.</summary>
    public int? PerStep { get; init; }

    /// <summary>Gets the provider's Rect field.</summary>
    public BoundingRectangle? Rect { get; init; }

    /// <summary>Gets the provider's Ring field.</summary>
    public SearchRing? Ring { get; init; }

    /// <summary>Gets the provider's SotMode field.</summary>
    public string? SotMode { get; init; }

    /// <summary>Gets the provider's StbFltrEquiv field.</summary>
    public bool? StbFltrEquiv { get; init; }

    /// <summary>Gets the provider's StbLoc field.</summary>
    public RequestLocation? StbLoc { get; init; }

    /// <summary>Gets the provider's Time field.</summary>
    public string? Time { get; init; }

    /// <summary>Gets the provider's TimeB field.</summary>
    public string? TimeB { get; init; }

    /// <summary>Gets the provider's TimeE field.</summary>
    public string? TimeE { get; init; }

    /// <summary>Gets the provider's Type field.</summary>
    public string? Type { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}