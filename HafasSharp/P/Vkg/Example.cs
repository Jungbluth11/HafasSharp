using System.Text.Json.Nodes;

namespace HafasSharp.P.Vkg;

/// <summary>Provides a sample location query for <c>vkg</c>.</summary>
public static class Example
{
    /// <summary>Searches for <c>steingasse</c> using the <c>vkg</c> profile.</summary>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task whose result is the array of matching locations.</returns>
    public static Task<JsonNode?> RunAsync(string userAgent, CancellationToken cancellationToken = default)
    {
        return ProviderExample.RunLocationsAsync("vkg", "steingasse", userAgent, 3, cancellationToken);
    }
}