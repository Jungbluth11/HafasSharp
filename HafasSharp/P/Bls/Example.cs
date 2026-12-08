using System.Text.Json.Nodes;

namespace HafasSharp.P.Bls;

/// <summary>Provides a sample location query for <c>bls</c>.</summary>
public static class Example
{
    /// <summary>Searches for <c>münsingen spital</c> using the <c>bls</c> profile.</summary>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task whose result is the array of matching locations.</returns>
    public static Task<JsonNode?> RunAsync(string userAgent, CancellationToken cancellationToken = default)
    {
        return ProviderExample.RunLocationsAsync("bls", "münsingen spital", userAgent, 3, cancellationToken);
    }
}