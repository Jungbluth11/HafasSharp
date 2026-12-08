namespace HafasSharp.Lib;

/// <summary>Validates provider profile configuration before use.</summary>
public static class ValidateProfile
{
    /// <summary>Checks the endpoint, credentials configuration, products, and time zone.</summary>
    /// <param name="profile">The provider profile.</param>
    public static void Validate(HafasProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (!profile.Endpoint.IsAbsoluteUri || profile.Endpoint.Scheme is not ("http" or "https"))
        {
            throw new ArgumentException("The profile endpoint must be an absolute HTTP or HTTPS URI.", nameof(profile));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(profile.Language);
        ArgumentException.ThrowIfNullOrWhiteSpace(profile.TimeZoneId);
        ArgumentNullException.ThrowIfNull(profile.Client);
        ArgumentNullException.ThrowIfNull(profile.Authentication);

        if ((profile.AddChecksum || profile.AddMicMac) && string.IsNullOrEmpty(profile.Salt))
        {
            throw new ArgumentException("A request salt is required when checksum or MicMac authentication is enabled.",
                nameof(profile));
        }

        HashSet<string> productIds = new(StringComparer.Ordinal);

        foreach (HafasProduct product in profile.Products)
        {
            if (string.IsNullOrWhiteSpace(product.Id))
            {
                throw new ArgumentException("Product IDs must be non-empty.", nameof(profile));
            }

            if (!productIds.Add(product.Id))
            {
                throw new ArgumentException($"Duplicate product ID '{product.Id}'.", nameof(profile));
            }

            if (product.Bitmasks.Count == 0 || product.Bitmasks.Any(mask => mask <= 0))
            {
                throw new ArgumentException($"Product '{product.Id}' must define positive bitmasks.", nameof(profile));
            }
        }

        _ = TimeZoneInfo.FindSystemTimeZoneById(profile.TimeZoneId);
    }
}