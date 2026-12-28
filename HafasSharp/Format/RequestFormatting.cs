using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Default HAFAS mgate request formatters shared by provider profiles.</summary>
public static class RequestFormatting
{
    /// <summary>Converts decimal degrees to mgate integer microdegrees.</summary>
    /// <param name="coordinate">The coordinate in decimal degrees.</param>
    /// <returns>The rounded integer number of microdegrees.</returns>
    public static int FormatCoord(double coordinate)
    {
        return RoundLikeJavaScript(coordinate * 1_000_000);
    }

    /// <summary>Formats the local date as <c>yyyyMMdd</c>.</summary>
    /// <param name="value">The instant to convert.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <returns>The date string in the selected time zone.</returns>
    public static string FormatDate(DateTimeOffset value, TimeZoneInfo? timeZone = null)
    {
        return TimeZoneInfo.ConvertTime(value, timeZone ?? TimeZoneInfo.Utc).ToString("yyyyMMdd", CultureInfo.InvariantCulture);
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatJourneyMatchRequest(string lineNameOrTripNumber, bool onlyCurrentlyRunning = true,
        JsonArray? journeyFilters = null, DateTimeOffset? when = null, DateTimeOffset? fromWhen = null,
        DateTimeOffset? untilWhen = null, string? currentlyStoppingAt = null, string? lineName = null,
        IReadOnlyList<string>? operatorNames = null, JsonArray? additionalFilters = null, TimeZoneInfo? timeZone = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            FormatJourneyMatchRequestJson(lineNameOrTripNumber, onlyCurrentlyRunning, journeyFilters, when, fromWhen, untilWhen,
                currentlyStoppingAt, lineName, operatorNames, additionalFilters, timeZone);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>JourneyMatch</c> service request.</summary>
    /// <param name="lineNameOrTripNumber">The line name or trip number to match, or <c>*</c> for any trip.</param>
    /// <param name="onlyCurrentlyRunning">Whether to restrict results to trips that are currently running.</param>
    /// <param name="journeyFilters">Optional mgate journey filters.</param>
    /// <param name="when">An optional reference time for the search.</param>
    /// <param name="fromWhen">The optional start of the search window.</param>
    /// <param name="untilWhen">The optional end of the search window.</param>
    /// <param name="currentlyStoppingAt">An optional stop ID to filter by.</param>
    /// <param name="lineName">An optional line name to filter by.</param>
    /// <param name="operatorNames">An optional nonempty list of operator names to filter by.</param>
    /// <param name="additionalFilters">Additional mgate journey filter objects.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <returns>The <c>JourneyMatch</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatJourneyMatchRequestJson(string lineNameOrTripNumber, bool onlyCurrentlyRunning = true,
        JsonArray? journeyFilters = null, DateTimeOffset? when = null, DateTimeOffset? fromWhen = null,
        DateTimeOffset? untilWhen = null, string? currentlyStoppingAt = null, string? lineName = null,
        IReadOnlyList<string>? operatorNames = null, JsonArray? additionalFilters = null, TimeZoneInfo? timeZone = null)
    {
        JsonArray filters = journeyFilters?.DeepClone().AsArray() ?? new JsonArray();

        if (!string.IsNullOrWhiteSpace(currentlyStoppingAt))
        {
            filters.Add(new JsonObject {["mode"] = "INC", ["type"] = "STATIONS", ["value"] = currentlyStoppingAt});
        }

        if (!string.IsNullOrWhiteSpace(lineName))
        {
            filters.Add(new JsonObject {["mode"] = "INC", ["type"] = "LINE", ["value"] = lineName});
        }

        if (operatorNames is {Count: > 0})
        {
            filters.Add(new JsonObject {["mode"] = "INC", ["type"] = "OP", ["value"] = string.Join(",", operatorNames)});
        }

        if (additionalFilters is not null)
        {
            foreach (JsonNode? filter in additionalFilters)
            {
                filters.Add(filter?.DeepClone());
            }
        }

        JsonObject request = new() {["input"] = lineNameOrTripNumber, ["onlyCR"] = onlyCurrentlyRunning, ["jnyFltrL"] = filters};

        AddDateAndTime(request, "date", "time", when, timeZone);
        AddDateAndTime(request, "dateB", "timeB", fromWhen, timeZone);
        AddDateAndTime(request, "dateE", "timeE", untilWhen, timeZone);

        return new() {["cfg"] = new JsonObject {["polyEnc"] = "GPA"}, ["meth"] = "JourneyMatch", ["req"] = request};
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatJourneysFromTripRequest(string tripId, string previousStopId,
        DateTimeOffset departureAtPreviousStop, string destinationId, int transferTimeMinutes = 0, bool stopovers = false,
        bool tickets = false, bool polylines = false, TimeZoneInfo? timeZone = null, JsonArray? journeyFilters = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            FormatJourneysFromTripRequestJson(tripId, previousStopId, departureAtPreviousStop, destinationId, transferTimeMinutes,
                stopovers, tickets, polylines, timeZone, journeyFilters);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>SearchOnTrip</c> service request.</summary>
    /// <param name="tripId">The existing trip's provider ID.</param>
    /// <param name="previousStopId">The ID of a stop already passed on the trip.</param>
    /// <param name="departureAtPreviousStop">The departure time at that stop. It must precede the current time.</param>
    /// <param name="destinationId">The provider's destination station or stop ID.</param>
    /// <param name="transferTimeMinutes">The minimum transfer time in minutes.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="tickets">Whether to request fares and ticket offers.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="journeyFilters">Optional mgate journey filters.</param>
    /// <returns>The <c>SearchOnTrip</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatJourneysFromTripRequestJson(string tripId, string previousStopId,
        DateTimeOffset departureAtPreviousStop, string destinationId, int transferTimeMinutes = 0,
        bool stopovers = false, bool tickets = false, bool polylines = false,
        TimeZoneInfo? timeZone = null, JsonArray? journeyFilters = null)
    {
        return new()
        {
            ["cfg"] = new JsonObject {["polyEnc"] = "GPA"},
            ["meth"] = "SearchOnTrip",
            ["req"] = new JsonObject
            {
                ["sotMode"] = "JI",
                ["jid"] = tripId,
                ["locData"] =
                    new JsonObject
                    {
                        ["loc"] = Station.FormatJson(previousStopId),
                        ["type"] = "DEP",
                        ["date"] = FormatDate(departureAtPreviousStop, timeZone),
                        ["time"] = FormatTime(departureAtPreviousStop, timeZone)
                    },
                ["arrLocL"] = new JsonArray(Station.FormatJson(destinationId)),
                ["jnyFltrL"] = journeyFilters?.DeepClone() ?? new JsonArray(),
                ["getPasslist"] = stopovers,
                ["getPolyline"] = polylines,
                ["minChgTime"] = transferTimeMinutes,
                ["getTariff"] = tickets
            }
        };
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatLinesRequest(string query, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatLinesRequestJson(query);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>LineMatch</c> service request.</summary>
    /// <param name="query">The search text.</param>
    /// <returns>The <c>LineMatch</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatLinesRequestJson(string query)
    {
        return new() {["meth"] = "LineMatch", ["req"] = new JsonObject {["input"] = query}};
    }

    /// <summary>Returns the built-in RequestLocation model for this operation.</summary>
    public static RequestLocation FormatLocation(string id, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatLocationJson(id);

        return result.Deserialize<RequestLocation>(StructResult.Options);
    }

    /// <summary>Encodes location types as <c>ALL</c> or a combination of <c>S</c>, <c>A</c>, and <c>P</c>.</summary>
    /// <param name="stops">Whether to include stations and stops.</param>
    /// <param name="addresses">Whether to include addresses.</param>
    /// <param name="poi">Whether to include points of interest.</param>
    /// <returns>The mgate location-type code.</returns>
    public static string FormatLocationFilter(bool stops, bool addresses, bool poi)
    {
        return stops && addresses && poi
            ? "ALL"
            : string.Concat(stops ? "S" : "", addresses ? "A" : "", poi ? "P" : "");
    }

    /// <summary>Formats a station ID as an mgate station location.</summary>
    /// <param name="id">The provider's location identifier.</param>
    /// <returns>The formatted mgate station.</returns>
    public static JsonObject FormatLocationJson(string id)
    {
        return Station.FormatJson(id);
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatLocationsRequest(string query, int results = 5, bool fuzzy = true, bool stops = true,
        bool addresses = true, bool poi = true, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatLocationsRequestJson(query, results, fuzzy, stops, addresses, poi);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>LocMatch</c> service request.</summary>
    /// <param name="query">The search text.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="fuzzy">Whether to allow approximate matches.</param>
    /// <param name="stops">Whether to include stations and stops.</param>
    /// <param name="addresses">Whether to include addresses.</param>
    /// <param name="poi">Whether to include points of interest.</param>
    /// <returns>The <c>LocMatch</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatLocationsRequestJson(string query, int results = 5, bool fuzzy = true,
        bool stops = true, bool addresses = true, bool poi = true)
    {
        return new()
        {
            ["cfg"] = new JsonObject {["polyEnc"] = "GPA"},
            ["meth"] = "LocMatch",
            ["req"] = new JsonObject
            {
                ["input"] = new JsonObject
                {
                    ["loc"] = new JsonObject
                    {
                        ["type"] = FormatLocationFilter(stops, addresses, poi),
                        ["name"] = fuzzy ? query + "?" : query
                    },
                    ["maxLoc"] = results,
                    ["field"] = "S"
                }
            }
        };
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatNearbyRequest(double latitude, double longitude, int? distanceMeters = null,
        int results = 8, bool stops = true, bool poi = false, JsonArray? locationFilters = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            FormatNearbyRequestJson(latitude, longitude, distanceMeters, results, stops, poi, locationFilters);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>LocGeoPos</c> service request.</summary>
    /// <param name="latitude">The latitude in decimal degrees.</param>
    /// <param name="longitude">The longitude in decimal degrees.</param>
    /// <param name="distanceMeters">The search radius in meters. Use <see langword="null" /> or zero for no limit.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="stops">Whether to include stations and stops.</param>
    /// <param name="poi">Whether to include points of interest.</param>
    /// <param name="locationFilters">Optional mgate location filters.</param>
    /// <returns>The <c>LocGeoPos</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatNearbyRequestJson(double latitude, double longitude, int? distanceMeters = null,
        int results = 8, bool stops = true, bool poi = false, JsonArray? locationFilters = null)
    {
        return new()
        {
            ["cfg"] = new JsonObject {["polyEnc"] = "GPA"},
            ["meth"] = "LocGeoPos",
            ["req"] = new JsonObject
            {
                ["ring"] = new JsonObject
                {
                    ["cCrd"] = new JsonObject {["x"] = FormatCoord(longitude), ["y"] = FormatCoord(latitude)},
                    ["maxDist"] = distanceMeters is null or 0 ? -1 : distanceMeters.Value,
                    ["minDist"] = 0
                },
                ["locFltrL"] = locationFilters?.DeepClone() ?? new JsonArray(),
                ["getPOIs"] = poi,
                ["getStops"] = stops,
                ["maxLoc"] = results
            }
        };
    }

    /// <summary>Returns the built-in RequestFilter model for this operation.</summary>
    public static RequestFilter FormatProductsFilter(HafasProfile profile, IReadOnlyDictionary<string, bool>? selection = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatProductsFilterJson(profile, selection);

        return result.Deserialize<RequestFilter>(StructResult.Options);
    }

    /// <summary>Encodes the selected provider products as an mgate <c>PROD</c> inclusion filter.</summary>
    /// <param name="profile">The provider profile.</param>
    /// <param name="selection">Overrides keyed by product ID. Entries omitted from the dictionary use the profile defaults.</param>
    /// <returns>The mgate filter object with the selected product mask.</returns>
    public static JsonObject FormatProductsFilterJson(HafasProfile profile, IReadOnlyDictionary<string, bool>? selection = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.Products.Length == 0)
        {
            throw new InvalidOperationException(
                "The profile must define at least one product before product filtering can be used.");
        }

        selection ??= new Dictionary<string, bool>();
        Dictionary<string, HafasProduct> known = profile.Products.ToDictionary(product => product.Id, StringComparer.Ordinal);

        foreach (string key in selection.Keys)
        {
            if (!known.ContainsKey(key))
            {
                throw new ArgumentException($"Unknown product '{key}'.", nameof(selection));
            }
        }

        int mask = 0;
        int count = 0;

        foreach (HafasProduct product in profile.Products)
        {
            if (!selection.TryGetValue(product.Id, out bool included))
            {
                included = product.IsDefault;
            }

            if (!included)
            {
                continue;
            }

            count++;

            foreach (int bit in product.Bitmasks)
            {
                mask |= bit;
            }
        }

        if (count == 0)
        {
            throw new ArgumentException("At least one product must be selected.", nameof(selection));
        }

        return new() {["type"] = "PROD", ["mode"] = "INC", ["value"] = mask.ToString(CultureInfo.InvariantCulture)};
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatRadarRequest(double north, double west, double south, double east, DateTimeOffset when,
        double durationSeconds = 30, int frames = 3, int results = 256, TimeZoneInfo? timeZone = null,
        JsonArray? journeyFilters = null, string? journeyId = null, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            FormatRadarRequestJson(north, west, south, east, when, durationSeconds, frames, results, timeZone, journeyFilters,
                journeyId);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>JourneyGeoPos</c> service request.</summary>
    /// <param name="north">The northern latitude in decimal degrees.</param>
    /// <param name="west">The western longitude in decimal degrees.</param>
    /// <param name="south">The southern latitude in decimal degrees.</param>
    /// <param name="east">The eastern longitude in decimal degrees.</param>
    /// <param name="when">The reference time for the request.</param>
    /// <param name="durationSeconds">The observation window in seconds.</param>
    /// <param name="frames">The number of position frames requested.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="journeyFilters">Optional mgate journey filters.</param>
    /// <param name="journeyId">An optional provider trip ID to restrict results to.</param>
    /// <returns>The <c>JourneyGeoPos</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatRadarRequestJson(double north, double west, double south, double east,
        DateTimeOffset when, double durationSeconds = 30, int frames = 3, int results = 256,
        TimeZoneInfo? timeZone = null, JsonArray? journeyFilters = null, string? journeyId = null)
    {
        return new()
        {
            ["meth"] = "JourneyGeoPos",
            ["req"] = new JsonObject
            {
                ["maxJny"] = results,
                ["onlyRT"] = false,
                ["date"] = FormatDate(when, timeZone),
                ["time"] = FormatTime(when, timeZone),
                ["rect"] = new JsonObject
                {
                    ["llCrd"] = new JsonObject {["x"] = FormatCoord(west), ["y"] = FormatCoord(south)},
                    ["urCrd"] = new JsonObject {["x"] = FormatCoord(east), ["y"] = FormatCoord(north)}
                },
                ["perSize"] = RoundLikeJavaScript(durationSeconds * 1000),
                ["perStep"] = RoundLikeJavaScript(durationSeconds / Math.Max(frames, 1) * 1000),
                ["ageOfReport"] = true,
                ["jnyFltrL"] = WithJourneyIdFilter(journeyFilters, journeyId),
                ["trainPosMode"] = "CALC"
            }
        };
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatReachableFromRequest(string stationId, DateTimeOffset when,
        int? maxDurationMinutes = null, int maxTransfers = 5, TimeZoneInfo? timeZone = null, JsonArray? journeyFilters = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            FormatReachableFromRequestJson(stationId, when, maxDurationMinutes, maxTransfers, timeZone, journeyFilters);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatReachableFromRequest(JsonObject location, DateTimeOffset when,
        int? maxDurationMinutes = null, int maxTransfers = 5, TimeZoneInfo? timeZone = null, JsonArray? journeyFilters = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            FormatReachableFromRequestJson(location, when, maxDurationMinutes, maxTransfers, timeZone, journeyFilters);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>LocGeoReach</c> service request.</summary>
    /// <param name="stationId">The provider's station or stop ID.</param>
    /// <param name="when">The reference time for the request.</param>
    /// <param name="maxDurationMinutes">The maximum journey duration in minutes, or <see langword="null" /> for no limit.</param>
    /// <param name="maxTransfers">The maximum number of transfers.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="journeyFilters">Optional mgate journey filters.</param>
    /// <returns>The <c>LocGeoReach</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatReachableFromRequestJson(string stationId, DateTimeOffset when,
        int? maxDurationMinutes = null, int maxTransfers = 5, TimeZoneInfo? timeZone = null,
        JsonArray? journeyFilters = null)
    {
        return FormatReachableFromRequestJson(Station.FormatJson(stationId), when, maxDurationMinutes, maxTransfers, timeZone,
            journeyFilters);
    }

    /// <summary>Builds a <c>LocGeoReach</c> service request.</summary>
    /// <param name="location">The starting location in mgate format.</param>
    /// <param name="when">The reference time for the request.</param>
    /// <param name="maxDurationMinutes">The maximum journey duration in minutes, or <see langword="null" /> for no limit.</param>
    /// <param name="maxTransfers">The maximum number of transfers.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="journeyFilters">Optional mgate journey filters.</param>
    /// <returns>The <c>LocGeoReach</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatReachableFromRequestJson(JsonObject location, DateTimeOffset when,
        int? maxDurationMinutes = null, int maxTransfers = 5, TimeZoneInfo? timeZone = null,
        JsonArray? journeyFilters = null)
    {
        return new()
        {
            ["meth"] = "LocGeoReach",
            ["req"] = new JsonObject
            {
                ["loc"] = location.DeepClone(),
                ["maxDur"] = maxDurationMinutes ?? -1,
                ["maxChg"] = maxTransfers,
                ["date"] = FormatDate(when, timeZone),
                ["time"] = FormatTime(when, timeZone),
                ["period"] = 120,
                ["jnyFltrL"] = journeyFilters?.DeepClone() ?? new JsonArray()
            }
        };
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatRefreshJourneyRequest(string contextToken, bool stopovers = false, bool polylines = false,
        bool tickets = false, bool useOutReconList = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatRefreshJourneyRequestJson(contextToken, stopovers, polylines, tickets, useOutReconList);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>Reconstruction</c> service request.</summary>
    /// <param name="contextToken">The reconstruction token of the journey.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="tickets">Whether to request fares and ticket offers.</param>
    /// <param name="useOutReconList">Whether to send the refresh token in <c>outReconL</c> instead of <c>ctxRecon</c>.</param>
    /// <returns>The <c>Reconstruction</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatRefreshJourneyRequestJson(string contextToken, bool stopovers = false,
        bool polylines = false, bool tickets = false, bool useOutReconList = false)
    {
        JsonObject request = new()
        {
            ["getIST"] = true, ["getPasslist"] = stopovers, ["getPolyline"] = polylines, ["getTariff"] = tickets
        };

        if (useOutReconList)
        {
            request["outReconL"] = new JsonArray(new JsonObject {["ctx"] = contextToken});
        }
        else
        {
            request["ctxRecon"] = contextToken;
        }

        return new() {["meth"] = "Reconstruction", ["req"] = request};
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatRemarksRequest(DateTimeOffset? from = null, DateTimeOffset? to = null, int? results = 100,
        bool polylines = false, TimeZoneInfo? timeZone = null, JsonArray? productFilters = null, bool supportsPolylines = true,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            FormatRemarksRequestJson(from, to, results, polylines, timeZone, productFilters, supportsPolylines);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>HimSearch</c> service request.</summary>
    /// <param name="from">The optional start of the search window.</param>
    /// <param name="to">The optional end of the search window.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="productFilters">Optional mgate product filters.</param>
    /// <param name="supportsPolylines">Whether to include the provider's <c>getPolyline</c> flag.</param>
    /// <returns>The <c>HimSearch</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatRemarksRequestJson(DateTimeOffset? from = null, DateTimeOffset? to = null,
        int? results = 100, bool polylines = false, TimeZoneInfo? timeZone = null,
        JsonArray? productFilters = null, bool supportsPolylines = true)
    {
        JsonObject request = new() {["himFltrL"] = productFilters?.DeepClone() ?? new JsonArray()};

        if (supportsPolylines)
        {
            request["getPolyline"] = polylines;
        }

        if (results.HasValue)
        {
            request["maxNum"] = results.Value;
        }

        if (from.HasValue)
        {
            request["dateB"] = FormatDate(from.Value, timeZone);
            request["timeB"] = FormatTime(from.Value, timeZone);
        }

        if (to.HasValue)
        {
            request["dateE"] = FormatDate(to.Value, timeZone);
            request["timeE"] = FormatTime(to.Value, timeZone);
        }

        return new() {["meth"] = "HimSearch", ["req"] = request};
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatStationBoardRequest(string stationId, string type, DateTimeOffset when,
        int durationMinutes = 10, int? results = null, JsonArray? lineFilters = null, TimeZoneInfo? timeZone = null,
        string? lineId = null, string? directionId = null, bool includeRelatedStations = true, bool supportsPasslist = false,
        bool supportsEquivalentStops = false, bool stopovers = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            FormatStationBoardRequestJson(stationId, type, when, durationMinutes, results, lineFilters, timeZone, lineId,
                directionId, includeRelatedStations, supportsPasslist, supportsEquivalentStops, stopovers);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>StationBoard</c> service request.</summary>
    /// <param name="stationId">The provider's station or stop ID.</param>
    /// <param name="type">The station board type, such as <c>DEP</c> or <c>ARR</c>.</param>
    /// <param name="when">The reference time for the request.</param>
    /// <param name="durationMinutes">The search window in minutes.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="lineFilters">Optional mgate filters for station board entries.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="lineId">A line ID to filter by, if supplied.</param>
    /// <param name="directionId">A destination station ID to filter by, if supplied.</param>
    /// <param name="includeRelatedStations">Whether to include equivalent stations when supported by the provider.</param>
    /// <param name="supportsPasslist">Whether to include the provider's <c>getPasslist</c> flag.</param>
    /// <param name="supportsEquivalentStops">Whether to include the provider's <c>stbFltrEquiv</c> flag.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <returns>The <c>StationBoard</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatStationBoardRequestJson(string stationId, string type, DateTimeOffset when,
        int durationMinutes = 10, int? results = null, JsonArray? lineFilters = null, TimeZoneInfo? timeZone = null,
        string? lineId = null, string? directionId = null, bool includeRelatedStations = true,
        bool supportsPasslist = false, bool supportsEquivalentStops = false, bool stopovers = false)
    {
        JsonObject request = new()
        {
            ["type"] = type,
            ["date"] = FormatDate(when, timeZone),
            ["time"] = FormatTime(when, timeZone),
            ["stbLoc"] = Station.FormatJson(stationId),
            ["jnyFltrL"] = lineFilters?.DeepClone() ?? new JsonArray(),
            ["dur"] = durationMinutes
        };

        if (results.HasValue)
        {
            request["maxJny"] = results.Value;
        }

        if (!string.IsNullOrWhiteSpace(directionId))
        {
            request["dirLoc"] = Station.FormatJson(directionId);
        }

        if (!string.IsNullOrWhiteSpace(lineId))
        {
            JsonArray filters = request["jnyFltrL"] as JsonArray ?? new JsonArray();
            filters.Add(new JsonObject {["type"] = "LINEID", ["mode"] = "INC", ["value"] = lineId});
            request["jnyFltrL"] = filters;
        }

        if (supportsPasslist)
        {
            request["getPasslist"] = stopovers;
        }

        if (supportsEquivalentStops)
        {
            request["stbFltrEquiv"] = !includeRelatedStations;
        }

        return new() {["meth"] = "StationBoard", ["req"] = request};
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatStopRequest(string stopId, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatStopRequestJson(stopId);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>LocDetails</c> service request.</summary>
    /// <param name="stopId">The provider's station or stop ID.</param>
    /// <returns>The <c>LocDetails</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatStopRequestJson(string stopId)
    {
        return new() {["meth"] = "LocDetails", ["req"] = new JsonObject {["locL"] = new JsonArray(Station.FormatJson(stopId))}};
    }

    /// <summary>Formats the local time as <c>HHmmss</c>.</summary>
    /// <param name="value">The instant to convert.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <returns>The time string in the selected time zone.</returns>
    public static string FormatTime(DateTimeOffset value, TimeZoneInfo? timeZone = null)
    {
        return TimeZoneInfo.ConvertTime(value, timeZone ?? TimeZoneInfo.Utc).ToString("HHmmss", CultureInfo.InvariantCulture);
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatTripRequest(string journeyId, bool polyline = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatTripRequestJson(journeyId, polyline);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>JourneyDetails</c> service request.</summary>
    /// <param name="journeyId">The provider's trip ID.</param>
    /// <param name="polyline">Whether to include route geometry.</param>
    /// <returns>The <c>JourneyDetails</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatTripRequestJson(string journeyId, bool polyline = false)
    {
        return new()
        {
            ["cfg"] = new JsonObject {["polyEnc"] = "GPA"},
            ["meth"] = "JourneyDetails",
            ["req"] = new JsonObject {["jid"] = journeyId, ["getPolyline"] = polyline}
        };
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatTripSearchRequest(string fromId, string toId, DateTimeOffset when, bool arriveBy = false,
        int transfers = -1, int transferTimeMinutes = 0, int? results = null, string? contextToken = null,
        bool stopovers = false, bool polylines = false, JsonArray? journeyFilters = null, bool supportsOutFrwd = true,
        string? walkingSpeed = null, string? viaStationId = null, bool startWithWalking = true, bool tickets = false,
        TimeZoneInfo? timeZone = null, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            FormatTripSearchRequestJson(fromId, toId, when, arriveBy, transfers, transferTimeMinutes, results, contextToken,
                stopovers, polylines, journeyFilters, supportsOutFrwd, walkingSpeed, viaStationId, startWithWalking, tickets,
                timeZone);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest FormatTripSearchRequest(JsonObject fromLocation, JsonObject toLocation, DateTimeOffset when,
        bool arriveBy = false, int transfers = -1, int transferTimeMinutes = 0, int? results = null, string? contextToken = null,
        bool stopovers = false, bool polylines = false, JsonArray? journeyFilters = null, bool supportsOutFrwd = true,
        string? walkingSpeed = null, JsonObject? viaLocation = null, bool startWithWalking = true, bool tickets = false,
        TimeZoneInfo? timeZone = null, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            FormatTripSearchRequestJson(fromLocation, toLocation, when, arriveBy, transfers, transferTimeMinutes, results,
                contextToken, stopovers, polylines, journeyFilters, supportsOutFrwd, walkingSpeed, viaLocation, startWithWalking,
                tickets, timeZone);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>TripSearch</c> service request.</summary>
    /// <param name="fromId">The provider's origin station ID.</param>
    /// <param name="toId">The provider's destination station ID.</param>
    /// <param name="when">The reference time for the request.</param>
    /// <param name="arriveBy">Whether to search by arrival deadline. Requires provider support.</param>
    /// <param name="transfers">The maximum number of transfers. Use <c>-1</c> for the provider default.</param>
    /// <param name="transferTimeMinutes">The minimum transfer time in minutes.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="contextToken">An optional earlier or later search reference.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="journeyFilters">Optional mgate journey filters.</param>
    /// <param name="supportsOutFrwd">Whether to include the <c>outFrwd</c> direction flag.</param>
    /// <param name="walkingSpeed">The walking speed (<c>slow</c>, <c>normal</c>, or <c>fast</c>) for supporting profiles.</param>
    /// <param name="viaStationId">An optional intermediate station ID.</param>
    /// <param name="startWithWalking">Whether to allow an initial walking leg.</param>
    /// <param name="tickets">Whether to request fares and ticket offers.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <returns>The <c>TripSearch</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatTripSearchRequestJson(string fromId, string toId, DateTimeOffset when,
        bool arriveBy = false, int transfers = -1, int transferTimeMinutes = 0, int? results = null,
        string? contextToken = null, bool stopovers = false, bool polylines = false, JsonArray? journeyFilters = null,
        bool supportsOutFrwd = true, string? walkingSpeed = null, string? viaStationId = null,
        bool startWithWalking = true, bool tickets = false, TimeZoneInfo? timeZone = null)
    {
        return FormatTripSearchRequestJson(Station.FormatJson(fromId), Station.FormatJson(toId), when, arriveBy, transfers,
            transferTimeMinutes, results, contextToken, stopovers, polylines, journeyFilters, supportsOutFrwd,
            walkingSpeed,
            string.IsNullOrWhiteSpace(viaStationId) ? null : new JsonObject {["loc"] = Station.FormatJson(viaStationId)},
            startWithWalking, tickets, timeZone);
    }

    /// <summary>Builds a <c>TripSearch</c> service request.</summary>
    /// <param name="fromLocation">The origin in mgate location format.</param>
    /// <param name="toLocation">The destination in mgate location format.</param>
    /// <param name="when">The reference time for the request.</param>
    /// <param name="arriveBy">Whether to search by arrival deadline. Requires provider support.</param>
    /// <param name="transfers">The maximum number of transfers. Use <c>-1</c> for the provider default.</param>
    /// <param name="transferTimeMinutes">The minimum transfer time in minutes.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="contextToken">An optional earlier or later search reference.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="journeyFilters">Optional mgate journey filters.</param>
    /// <param name="supportsOutFrwd">Whether to include the <c>outFrwd</c> direction flag.</param>
    /// <param name="walkingSpeed">The walking speed (<c>slow</c>, <c>normal</c>, or <c>fast</c>) for supporting profiles.</param>
    /// <param name="viaLocation">An optional mgate via entry containing a <c>loc</c> object.</param>
    /// <param name="startWithWalking">Whether to allow an initial walking leg.</param>
    /// <param name="tickets">Whether to request fares and ticket offers.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <returns>The <c>TripSearch</c> service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatTripSearchRequestJson(JsonObject fromLocation, JsonObject toLocation, DateTimeOffset when,
        bool arriveBy = false, int transfers = -1, int transferTimeMinutes = 0, int? results = null,
        string? contextToken = null, bool stopovers = false, bool polylines = false, JsonArray? journeyFilters = null,
        bool supportsOutFrwd = true, string? walkingSpeed = null, JsonObject? viaLocation = null,
        bool startWithWalking = true, bool tickets = false, TimeZoneInfo? timeZone = null)
    {
        ArgumentNullException.ThrowIfNull(fromLocation);
        ArgumentNullException.ThrowIfNull(toLocation);
        JsonArray gisFilters = new();

        if (walkingSpeed is not null)
        {
            gisFilters.Add(new JsonObject {["meta"] = "foot_speed_" + walkingSpeed, ["mode"] = "FB", ["type"] = "M"});
        }

        JsonObject request = new()
        {
            ["depLocL"] = new JsonArray(fromLocation.DeepClone()),
            ["arrLocL"] = new JsonArray(toLocation.DeepClone()),
            ["viaLocL"] = viaLocation is null ? new JsonArray() : new JsonArray(viaLocation.DeepClone()),
            ["jnyFltrL"] = journeyFilters?.DeepClone() ?? new JsonArray(),
            ["gisFltrL"] = gisFilters,
            ["getPasslist"] = stopovers,
            ["maxChg"] = transfers,
            ["minChgTime"] = transferTimeMinutes,
            ["getTariff"] = tickets,
            ["ushrp"] = startWithWalking,
            ["getPT"] = true,
            ["getIV"] = false,
            ["getPolyline"] = polylines
        };

        if (supportsOutFrwd)
        {
            request["outFrwd"] = !arriveBy;
        }

        if (contextToken is not null)
        {
            request["ctxScr"] = contextToken;
        }
        else
        {
            request["outDate"] = FormatDate(when, timeZone);
            request["outTime"] = FormatTime(when, timeZone);
        }

        if (results.HasValue)
        {
            request["numF"] = results.Value;
        }

        return new() {["cfg"] = new JsonObject {["polyEnc"] = "GPA"}, ["meth"] = "TripSearch", ["req"] = request};
    }

    private static void AddDateAndTime(JsonObject request, string dateKey, string timeKey,
        DateTimeOffset? value, TimeZoneInfo? timeZone)
    {
        if (!value.HasValue)
        {
            return;
        }

        request[dateKey] = FormatDate(value.Value, timeZone);
        request[timeKey] = FormatTime(value.Value, timeZone);
    }

    private static int RoundLikeJavaScript(double value)
    {
        return checked((int)Math.Floor(value + 0.5d));
    }

    private static JsonArray WithJourneyIdFilter(JsonArray? filters, string? journeyId)
    {
        JsonArray result = filters?.DeepClone().AsArray() ?? new JsonArray();

        if (!string.IsNullOrEmpty(journeyId))
        {
            result.Add(new JsonObject {["mode"] = "INC", ["type"] = "JID", ["value"] = journeyId});
        }

        return result;
    }
}