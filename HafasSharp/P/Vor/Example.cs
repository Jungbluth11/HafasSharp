using System.Text.Json.Nodes;

namespace HafasSharp.P.Vor;

/// <summary>Provides a sample location query for <c>vor</c>.</summary>
public static class Example
{
    /// <summary>Searches for <c>schlossplatz</c> using the <c>vor</c> profile.</summary>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task whose result is the array of matching locations.</returns>
    public static Task<JsonNode?> RunAsync(string userAgent, CancellationToken cancellationToken = default)
    {
        return ProviderExample.RunLocationsAsync("vor", "schlossplatz", userAgent, 3, cancellationToken);
    }
}