namespace HafasSharp.Format;

/// <summary>Encodes location types as <c>ALL</c> or a combination of <c>S</c>, <c>A</c>, and <c>P</c>.</summary>
public static class LocationFilter
{
    /// <summary>Encodes location types as <c>ALL</c> or a combination of <c>S</c>, <c>A</c>, and <c>P</c>.</summary>
    /// <param name="stops">Whether to include stations and stops.</param>
    /// <param name="addresses">Whether to include addresses.</param>
    /// <param name="pointsOfInterest">Whether to include points of interest.</param>
    /// <returns>The mgate location-type code.</returns>
    public static string Format(bool stops, bool addresses, bool pointsOfInterest)
    {
        return RequestFormatting.FormatLocationFilter(stops, addresses, pointsOfInterest);
    }
}