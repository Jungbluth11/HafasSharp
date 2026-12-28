using System.Text.Json.Nodes;
using HafasSharp.Format;

namespace HafasSharp.P.Db;

/// <summary>DB-specific options applied to journey search and reconstruction requests.</summary>
public sealed record JourneyOptions
{
    /// <summary>Gets the traveler's age in years. Supply either this property or <see cref="AgeGroup" />.</summary>
    public int? Age { get; init; }

    /// <summary>Gets the DB traveler category. Defaults to adult when both age options are omitted.</summary>
    public string? AgeGroup { get; init; }

    /// <summary>Gets whether to require bicycle carriage.</summary>
    public bool Bike { get; init; }

    /// <summary>Gets whether to request first-class fare data.</summary>
    public bool FirstClass { get; init; }

    /// <summary>Gets whether to generate offer selection URLs from provider fare data.</summary>
    public bool GenerateUnreliableTicketUrls { get; init; }

    /// <summary>Gets the encoded DB loyalty card ID, if applicable.</summary>
    public int? LoyaltyCardId { get; init; }

    /// <summary>Gets the DB routing mode. Defaults to <see cref="RoutingModes.Realtime" />.</summary>
    public string RoutingMode { get; init; } = RoutingModes.Realtime;

    /// <summary>Gets whether to request fare and ticket data.</summary>
    public bool Tickets { get; init; }
}

/// <summary>Applies DB-specific fare and routing fields to mgate service requests.</summary>
public static class JourneyRequestFormatting
{
    /// <summary>Adds DB routing, fare, and bicycle options to a service request in place.</summary>
    /// <param name="serviceRequest">The mgate service object containing a <c>req</c> object.</param>
    /// <param name="options">The DB journey options.</param>
    /// <param name="refresh">Whether the request reconstructs an existing journey.</param>
    public static void Apply(JsonObject serviceRequest, JourneyOptions options, bool refresh = false)
    {
        ArgumentNullException.ThrowIfNull(serviceRequest);
        ArgumentNullException.ThrowIfNull(options);

        if (options.Age.HasValue && options.AgeGroup is not null)
        {
            throw new ArgumentException("Age and age group are mutually exclusive. Set only Age.", nameof(options));
        }

        if (options.Age is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Age cannot be negative.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(options.RoutingMode);

        if (serviceRequest["req"] is not JsonObject request)
        {
            throw new ArgumentException("The service request must contain an object-valued 'req' property.",
                nameof(serviceRequest));
        }

        JsonObject? config = serviceRequest["cfg"] as JsonObject;

        if (config is null)
        {
            serviceRequest["cfg"] = config = new();
        }

        config["rtMode"] = options.RoutingMode;

        if (options.Bike)
        {
            JsonArray? filters = request["jnyFltrL"] as JsonArray;

            if (filters is null)
            {
                request["jnyFltrL"] = filters = new();
            }

            if (!filters.OfType<JsonObject>().Any(filter => filter["type"]?.ToString() == "BC"))
            {
                filters.Add(Filters.Bike);
            }
        }

        request["getTariff"] = options.Tickets;
        request["trfReq"] = FormatFareRequest(options, refresh && options.Tickets);
    }

    private static JsonObject FormatFareRequest(JourneyOptions options, bool includeTicketType)
    {
        string ageGroup = options.Age.HasValue ? Agegroup.FromAge(options.Age.Value) : options.AgeGroup ?? Agegroup.Adult;

        JsonObject traveler = new()
        {
            ["type"] = ageGroup, ["redtnCard"] = options.LoyaltyCardId is int cardId ? JsonValue.Create(cardId) : null
        };

        if (options.Age.HasValue)
        {
            traveler["age"] = options.Age.Value;
        }

        JsonObject request = new()
        {
            ["jnyCl"] = options.FirstClass ? 1 : 2, ["tvlrProf"] = new JsonArray(traveler), ["cType"] = "PK"
        };

        if (includeTicketType)
        {
            request["rType"] = "DB-PE";
        }

        return request;
    }
}