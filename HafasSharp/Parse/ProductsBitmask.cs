namespace HafasSharp.Parse;

/// <summary>Maps a product bitmask to availability by profile product ID.</summary>
public static class ProductsBitmask
{
    /// <summary>Maps a product bitmask to availability by profile product ID.</summary>
    /// <param name="profile">The provider profile.</param>
    /// <param name="bitmask">The product class bits supplied by the provider.</param>
    /// <returns>A dictionary indicating which products are represented by the mask.</returns>
    public static IReadOnlyDictionary<string, bool> Parse(HafasProfile profile, long bitmask)
    {
        ArgumentNullException.ThrowIfNull(profile);

        Dictionary<string, bool> result =
            profile.Products.ToDictionary(product => product.Id, _ => false, StringComparer.Ordinal);

        foreach (HafasProduct product in profile.Products)
        {
            if (product.Bitmasks.Any(mask => mask > 0 && (bitmask & mask) == mask))
            {
                result[product.Id] = true;
            }
        }

        return result;
    }
}