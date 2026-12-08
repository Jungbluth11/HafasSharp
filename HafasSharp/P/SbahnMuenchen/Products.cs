namespace HafasSharp.P.SbahnMuenchen;

/// <summary>Provides the transport products defined by the <c>sbahn-muenchen</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>sbahn-muenchen</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("sbahn-muenchen").Products;
}