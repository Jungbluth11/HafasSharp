namespace HafasSharp.P.Svv;

/// <summary>Provides the transport products defined by the <c>svv</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>svv</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("svv").Products;
}