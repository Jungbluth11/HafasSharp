namespace HafasSharp.P.Vmt;

/// <summary>Provides the transport products defined by the <c>vmt</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>vmt</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("vmt").Products;
}