using System.Text.Json.Nodes;

namespace HafasSharp.P.Vbb;

/// <summary>Provides a sample location query for <c>vbb</c>.</summary>
public static class Example
{
    /// <summary>Searches for <c>hansaplatz</c> using the <c>vbb</c> profile.</summary>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task whose result is the array of matching locations.</returns>
    public static Task<JsonNode?> RunAsync(string userAgent, CancellationToken cancellationToken = default)
    {
        return ProviderExample.RunLocationsAsync("vbb", "hansaplatz", userAgent, 2, cancellationToken);
    }
}