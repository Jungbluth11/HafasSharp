namespace HafasSharp.P.Db;

/// <summary>DB traveler age categories used in fare requests.</summary>
public static class Agegroup
{
    /// <summary>DB code for adult travelers.</summary>
    public const string Adult = "E";

    /// <summary>DB code for travelers under six.</summary>
    public const string Baby = "B";

    /// <summary>DB code for children.</summary>
    public const string Child = "K";

    /// <summary>DB code for senior travelers.</summary>
    public const string Senior = "S";

    /// <summary>DB code for young adult travelers.</summary>
    public const string Young = "Y";

    /// <summary>Maps an age in years to its DB traveler category.</summary>
    /// <param name="age">The traveler's age in years.</param>
    /// <returns>The DB age category code.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The age is negative.</exception>
    public static string FromAge(int age)
    {
        return age switch
        {
            >= 0 and < 6 => Baby,
            >= 6 and < 15 => Child,
            >= 15 and < 27 => Young,
            >= 27 and < 65 => Adult,
            >= 65 => Senior,
            _ => throw new ArgumentOutOfRangeException(nameof(age), age, "Age must not be negative.")
        };
    }
}