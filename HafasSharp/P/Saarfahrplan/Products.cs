namespace HafasSharp.P.Saarfahrplan;

/// <summary>Provides the transport products defined by the <c>saarfahrplan</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>saarfahrplan</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("saarfahrplan").Products;
}