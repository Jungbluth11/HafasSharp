namespace HafasSharp.Parse;

/// <summary>Maps HAFAS prediction types to their normalized names.</summary>
public static class PrognosisType
{
    /// <summary>Maps HAFAS prediction types to their normalized names.</summary>
    /// <param name="value">The provider's prediction type.</param>
    /// <returns><c>prognosed</c>, <c>calculated</c>, or <see langword="null" /> for other values.</returns>
    public static string? Parse(string? value)
    {
        return value switch
        {
            "PROGNOSED" => "prognosed",
            "CALCULATED" => "calculated",
            _ => null
        };
    }
}