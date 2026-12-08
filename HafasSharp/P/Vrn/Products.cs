namespace HafasSharp.P.Vrn;

/// <summary>Provides the transport products defined by the <c>vrn</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>vrn</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("vrn").Products;
}