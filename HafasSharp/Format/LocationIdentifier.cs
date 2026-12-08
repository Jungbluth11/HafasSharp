using System.Text;

namespace HafasSharp.Format;

/// <summary>Serializes ordered mgate location identifier components as <c>key=value@</c> entries.</summary>
public static class LocationIdentifier
{
    /// <summary>Serializes ordered mgate location identifier components as <c>key=value@</c> entries.</summary>
    /// <param name="values">The key-value pairs to append in enumeration order.</param>
    /// <returns>The serialized mgate location identifier.</returns>
    public static string Format(IEnumerable<KeyValuePair<string, string>> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        StringBuilder result = new();

        foreach ((string key, string value) in values)
        {
            result.Append(key).Append('=').Append(value).Append('@');
        }

        return result.ToString();
    }
}