using System.Text.Json.Nodes;

namespace HafasSharp.P.MobilNrw;

/// <summary>Provides a sample location query for <c>mobil-nrw</c>.</summary>
public static class Example
{
    /// <summary>Searches for <c>soest</c> using the <c>mobil-nrw</c> profile.</summary>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task whose result is the array of matching locations.</returns>
    public static Task<JsonNode?> RunAsync(string userAgent, CancellationToken cancellationToken = default)
    {
        return ProviderExample.RunLocationsAsync("mobil-nrw", "soest", userAgent, 3, cancellationToken);
    }
}