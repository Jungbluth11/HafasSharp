using System.Text.Json.Nodes;

namespace HafasSharp.P.IrishRail;

/// <summary>Provides a sample location query for <c>irish-rail</c>.</summary>
public static class Example
{
    /// <summary>Searches for <c>Dublin</c> using the <c>irish-rail</c> profile.</summary>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task whose result is the array of matching locations.</returns>
    public static Task<JsonNode?> RunAsync(string userAgent, CancellationToken cancellationToken = default)
    {
        return ProviderExample.RunLocationsAsync("irish-rail", "Dublin", userAgent, 2, cancellationToken);
    }
}