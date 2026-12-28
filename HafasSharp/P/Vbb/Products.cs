namespace HafasSharp.P.Vbb;

/// <summary>Provides the transport products defined by the <c>vbb</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>vbb</c>.</summary>
    public static HafasProduct[] All => ProviderProfiles.Create("vbb").Products;
}