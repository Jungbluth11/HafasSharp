using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents a DB facility reported as a yes/no answer or a textual detail.</summary>
[JsonConverter(typeof(FacilityValueConverter))]
public readonly record struct FacilityValue(bool? Available, string? Description);