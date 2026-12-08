namespace HafasSharp.P.MobilNrw;

/// <summary>Provides the transport products defined by the <c>mobil-nrw</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>mobil-nrw</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("mobil-nrw").Products;
}