namespace HafasSharp.P.Db;

/// <summary>DB loyalty card names and HAFAS card codes.</summary>
public static class LoyaltyCards
{
    /// <summary>Identifies a BahnCard.</summary>
    public const string Bahncard = "BAHNCARD";

    /// <summary>Identifies a Swiss Generalabonnement.</summary>
    public const string GeneralAbo = "GENERALABONNEMENT";

    /// <summary>Identifies a Swiss Half Fare Travelcard.</summary>
    public const string HalbtaxAbo = "HALBTAXABO";

    /// <summary>Indicates travel without a loyalty card.</summary>
    public const string None = "NONE";

    /// <summary>Identifies a Schleswig-Holstein Card.</summary>
    public const string SchleswigHolsteinCard = "SHCARD";

    /// <summary>Identifies a Voordeelurenabonnement.</summary>
    public const string VoordeelurenAbo = "VOORDEELURENABO";

    /// <summary>Identifies an ÖBB Vorteilscard.</summary>
    public const string VorteilsCard = "VORTEILSCARD";

    /// <summary>Encodes a loyalty card as a DB fare request identifier.</summary>
    /// <param name="type">The card type code.</param>
    /// <param name="discount">The optional percentage discount.</param>
    /// <param name="travelClass">The optional travel class.</param>
    /// <param name="railplus">Whether the card includes Railplus.</param>
    /// <returns>The DB card identifier.</returns>
    public static int Format(string? type, int? discount = null, int? travelClass = null, bool railplus = false)
    {
        return type switch
        {
            Bahncard when discount == 25 => travelClass == 1 ? 1 : 2,
            Bahncard when discount == 50 => travelClass == 1 ? 3 : 4,
            VorteilsCard => 9,
            HalbtaxAbo => railplus ? 10 : 11,
            VoordeelurenAbo => railplus ? 12 : 13,
            SchleswigHolsteinCard => 14,
            GeneralAbo => 15,
            _ => 0
        };
    }

    /// <summary>Decodes a DB fare request card identifier.</summary>
    /// <param name="cardId">The encoded DB card identifier.</param>
    /// <returns>The decoded card details.</returns>
    public static LoyaltyCard Parse(int cardId)
    {
        return cardId switch
        {
            1 => new(Bahncard, 25, 1),
            2 => new(Bahncard, 25, 2),
            3 => new(Bahncard, 50, 1),
            4 => new(Bahncard, 50, 2),
            9 => new(VorteilsCard),
            10 => new(HalbtaxAbo, Railplus: true),
            11 => new(HalbtaxAbo, Railplus: false),
            12 => new(VoordeelurenAbo, Railplus: true),
            13 => new(VoordeelurenAbo, Railplus: false),
            14 => new(SchleswigHolsteinCard),
            15 => new(GeneralAbo),
            _ => new(None)
        };
    }
}

/// <summary>A loyalty card associated with a DB fare request.</summary>
/// <param name="Type">The card type code.</param>
/// <param name="Discount">The discount percentage, if applicable.</param>
/// <param name="TravelClass">The travel class, if applicable.</param>
/// <param name="Railplus">Whether the card includes Railplus, if applicable.</param>
public sealed record LoyaltyCard(string Type, int? Discount = null, int? TravelClass = null, bool? Railplus = null);