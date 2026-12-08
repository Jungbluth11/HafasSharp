namespace HafasSharp.P.Rejseplanen;

/// <summary>Provides the transport products defined by the <c>rejseplanen</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>rejseplanen</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("rejseplanen").Products;
}