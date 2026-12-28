using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.P.Kvb;

/// <summary>Provides a sample location query for <c>kvb</c>.</summary>
public static class Example
{
    /// <summary>Returns the built-in <c>Stop[]</c> model for this operation.</summary>
    public static async Task<Stop[]?> RunAsync(string userAgent, CancellationToken cancellationToken = default,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result = await RunJsonAsync(userAgent, cancellationToken).ConfigureAwait(false);

        return result?.Deserialize<Stop[]>(StructResult.Options);
    }

    /// <summary>Searches for <c>heumarkt</c> using the <c>kvb</c> profile.</summary>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task whose result is the array of matching locations.</returns>
    public static Task<JsonNode?> RunJsonAsync(string userAgent, CancellationToken cancellationToken = default)
    {
        return ProviderExample.RunLocationsJsonAsync("kvb", "heumarkt", userAgent, 3, cancellationToken);
    }
}