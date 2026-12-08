namespace HafasSharp.P.Nvv;

/// <summary>Provides the transport products defined by the <c>nvv</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>nvv</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("nvv").Products;
}