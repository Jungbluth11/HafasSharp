namespace HafasSharp.P.Cfl;

/// <summary>Provides the transport products defined by the <c>cfl</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>cfl</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("cfl").Products;
}