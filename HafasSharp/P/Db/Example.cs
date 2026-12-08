using System.Text.Json.Nodes;

namespace HafasSharp.P.Db;

/// <summary>Provides a sample location query for <c>db</c>.</summary>
public static class Example
{
    /// <summary>Searches for <c>Berlin Jungfernheide</c> using the <c>db</c> profile.</summary>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task whose result is the array of matching locations.</returns>
    public static Task<JsonNode?> RunAsync(string userAgent, CancellationToken cancellationToken = default)
    {
        return ProviderExample.RunLocationsAsync("db", "Berlin Jungfernheide", userAgent, null, cancellationToken);
    }
}