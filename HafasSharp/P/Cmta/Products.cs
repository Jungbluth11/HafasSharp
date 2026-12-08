namespace HafasSharp.P.Cmta;

/// <summary>Provides the transport products defined by the <c>cmta</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>cmta</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("cmta").Products;
}