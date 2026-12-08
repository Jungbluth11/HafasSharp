namespace HafasSharp.P.Sncb;

/// <summary>Provides the transport products defined by the <c>sncb</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>sncb</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("sncb").Products;
}