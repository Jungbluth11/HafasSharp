namespace HafasSharp.P.Oebb;

/// <summary>Provides the transport products defined by the <c>oebb</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>oebb</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("oebb").Products;
}