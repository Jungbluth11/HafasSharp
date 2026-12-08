namespace HafasSharp.P.Rsag;

/// <summary>Provides the transport products defined by the <c>rsag</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>rsag</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("rsag").Products;
}