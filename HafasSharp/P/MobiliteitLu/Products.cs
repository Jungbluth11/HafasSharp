namespace HafasSharp.P.MobiliteitLu;

/// <summary>Provides the transport products defined by the <c>mobiliteit-lu</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>mobiliteit-lu</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("mobiliteit-lu").Products;
}