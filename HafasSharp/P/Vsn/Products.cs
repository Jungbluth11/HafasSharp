namespace HafasSharp.P.Vsn;

/// <summary>Provides the transport products defined by the <c>vsn</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>vsn</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("vsn").Products;
}