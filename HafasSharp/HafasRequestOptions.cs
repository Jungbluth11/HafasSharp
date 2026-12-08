using System.Text.Json.Nodes;

namespace HafasSharp;

/// <summary>Optional settings and hooks applied to one HAFAS request.</summary>
public sealed class HafasRequestOptions
{
    /// <summary>Overrides the profile language for this request.</summary>
    public string? Language { get; init; }

    /// <summary>Overrides the DB routing mode for this request when using the DB profile.</summary>
    public string? RoutingMode { get; init; }

    /// <summary>Mutates the HTTP request after its default headers and body have been set.</summary>
    public Action<HafasRequestContext, HttpRequestMessage>? TransformRequest { get; init; }

    /// <summary>Transforms the complete mgate request body before it is serialized.</summary>
    public Func<HafasRequestContext, JsonObject, JsonObject>? TransformRequestBody { get; init; }
}

/// <summary>Context supplied to request transformation hooks.</summary>
/// <param name="Profile">The profile handling the request.</param>
/// <param name="Method">The mgate service method being called.</param>
/// <param name="Options">The effective per-request options supplied to the hooks.</param>
public sealed record HafasRequestContext(HafasProfile Profile, string Method, HafasRequestOptions Options);