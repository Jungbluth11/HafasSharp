using System.Text.Json.Nodes;

namespace HafasSharp.P.Salzburg;

/// <summary>Provides a sample location query for <c>salzburg</c>.</summary>
public static class Example
{
    /// <summary>Searches for <c>krankenhaus</c> using the <c>salzburg</c> profile.</summary>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task whose result is the array of matching locations.</returns>
    public static Task<JsonNode?> RunAsync(string userAgent, CancellationToken cancellationToken = default)
    {
        return ProviderExample.RunLocationsAsync("salzburg", "krankenhaus", userAgent, 3, cancellationToken);
    }
}