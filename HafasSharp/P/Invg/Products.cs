namespace HafasSharp.P.Invg;

/// <summary>Provides the transport products defined by the <c>invg</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>invg</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("invg").Products;
}