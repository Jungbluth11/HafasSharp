namespace HafasSharp.P.Db;

/// <summary>Provides the transport products defined by the <c>db</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>db</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("db").Products;
}