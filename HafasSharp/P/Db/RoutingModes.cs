namespace HafasSharp.P.Db;

/// <summary>DB Navigator routing modes.</summary>
public static class RoutingModes
{
    /// <summary>The DB <c>FULL</c> routing mode.</summary>
    public const string Full = "FULL";

    /// <summary>The DB <c>HYBRID</c> routing mode.</summary>
    public const string Hybrid = "HYBRID";

    /// <summary>The DB <c>INFOS</c> routing mode.</summary>
    public const string Infos = "INFOS";

    /// <summary>The DB <c>OFF</c> routing mode.</summary>
    public const string Off = "OFF";

    /// <summary>The DB <c>REALTIME</c> routing mode.</summary>
    public const string Realtime = "REALTIME";

    /// <summary>Uses the server's default routing mode.</summary>
    public const string ServerDefault = "SERVER_DEFAULT";
}