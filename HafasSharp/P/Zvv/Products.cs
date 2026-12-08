namespace HafasSharp.P.Zvv;

/// <summary>Provides the transport products defined by the <c>zvv</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>zvv</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("zvv").Products;
}