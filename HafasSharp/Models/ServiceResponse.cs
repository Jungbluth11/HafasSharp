using System.Text.Json;

namespace HafasSharp.Models;

/// <summary>Contains the unmodified payload of an arbitrary mgate service.</summary>
public readonly record struct ServiceResponse(JsonElement Payload);