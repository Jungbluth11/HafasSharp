namespace HafasSharp.P.Rmv;

/// <summary>Provides the transport products defined by the <c>rmv</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>rmv</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("rmv").Products;
}