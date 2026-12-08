using System.Text.Json.Nodes;

namespace HafasSharp.P;

/// <summary>Shared runner for the location-search examples accompanying provider profiles.</summary>
public static class ProviderExample
{
    /// <summary>Runs a provider's location-search example.</summary>
    /// <param name="providerName">The provider identifier from <see cref="ProviderProfiles.Names"/>.</param>
    /// <param name="query">The location search text.</param>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="results">The maximum number of returned locations, which defaults to five.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The parsed locations returned by the example query.</returns>
    public static async Task<JsonNode?> RunLocationsAsync(string providerName, string query, string userAgent,
        int? results = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(userAgent);

        using HafasClient client = new(ProviderProfiles.Create(providerName), userAgent);

        return await client.LocationsAsync(query, results ?? 5, cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}