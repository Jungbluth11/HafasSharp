namespace HafasSharp.Format;

/// <summary>Converts decimal degrees to mgate integer microdegrees.</summary>
public static class Coord
{
    /// <summary>Converts decimal degrees to mgate integer microdegrees.</summary>
    /// <param name="coordinate">The coordinate in decimal degrees.</param>
    /// <returns>The rounded integer number of microdegrees.</returns>
    public static int Format(double coordinate)
    {
        return RequestFormatting.FormatCoord(coordinate);
    }
}