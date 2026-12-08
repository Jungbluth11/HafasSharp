using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.P;

namespace HafasSharp.Tools.DebugCli;

/// <summary>Command-line entry point for calling a provider profile endpoint.</summary>
public static class Cli
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };
    private static readonly IReadOnlyDictionary<string, int> OptionsArgumentIndexes = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["departures"] = 1, ["arrivals"] = 1, ["journeys"] = 2, ["refreshJourney"] = 1,
        ["journeysFromTrip"] = 3, ["locations"] = 1, ["stop"] = 1, ["nearby"] = 1,
        ["trip"] = 1, ["tripsByName"] = 1, ["radar"] = 1, ["reachableFrom"] = 1,
        ["remarks"] = 0, ["lines"] = 1, ["serverInfo"] = 0
    };

    public static Task<int> Main(string[] args) => RunAsync(args);

    public static async Task<int> RunAsync(string[] args, TextWriter? output = null, TextWriter? error = null,
        CancellationToken cancellationToken = default)
    {
        output ??= Console.Out;
        error ??= Console.Error;
        if (args.Length == 0 || args.Any(argument => argument is "-h" or "--help"))
        {
            await output.WriteLineAsync(Usage).ConfigureAwait(false);
            return args.Length == 0 ? 2 : 0;
        }

        if (args.Length < 2)
        {
            await error.WriteLineAsync("Expected a provider name and endpoint method.").ConfigureAwait(false);
            await error.WriteLineAsync(Usage).ConfigureAwait(false);
            return 2;
        }

        try
        {
            var profile = ProviderProfiles.Create(args[0]);
            using var client = new global::HafasSharp.HafasClient(profile, "hafas-client debug CLI");
            var result = await InvokeAsync(client, args[1], args.Skip(2).ToArray(), cancellationToken).ConfigureAwait(false);
            await output.WriteLineAsync(result?.ToJsonString(JsonOptions) ?? "null").ConfigureAwait(false);
            return 0;
        }
        catch (Exception exception)
        {
            await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
            return 1;
        }
    }

    private static async Task<JsonNode?> InvokeAsync(global::HafasSharp.HafasClient client, string methodName,
        string[] rawArguments, CancellationToken cancellationToken)
    {
        var method = methodName switch
        {
            "departures" => "DeparturesAsync",
            "arrivals" => "ArrivalsAsync",
            "journeys" => "JourneysAsync",
            "refreshJourney" => "RefreshJourneyAsync",
            "journeysFromTrip" => "JourneysFromTripAsync",
            "locations" => "LocationsAsync",
            "stop" => "StopAsync",
            "nearby" => "NearbyAsync",
            "trip" => "TripAsync",
            "tripsByName" => "TripsByNameAsync",
            "radar" => "RadarAsync",
            "reachableFrom" => "ReachableFromAsync",
            "remarks" => "RemarksAsync",
            "lines" => "LinesAsync",
            "serverInfo" => "ServerInfoAsync",
            _ => throw new ArgumentException($"Unknown endpoint method '{methodName}'.")
        };

        var optionsIndex = OptionsArgumentIndexes[methodName];
        JsonObject? options = null;
        if (rawArguments.Length > optionsIndex)
        {
            options = ParseObject(rawArguments[optionsIndex], $"options argument for {methodName}");
            if (rawArguments.Length > optionsIndex + 1)
                throw new ArgumentException($"Too many arguments for '{methodName}'.");
        }

        var dataCount = Math.Min(rawArguments.Length, optionsIndex);
        var data = rawArguments.Take(dataCount).Select(ParseArgument).ToArray();
        var candidates = typeof(global::HafasSharp.HafasClient).GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Where(candidate => candidate.Name == method)
            .Where(candidate => candidate.GetParameters().Length >= dataCount)
            .ToArray();

        foreach (var candidate in candidates)
        {
            var parameters = candidate.GetParameters();
            var values = new object?[parameters.Length];
            var canInvoke = true;
            for (var index = 0; index < dataCount; index++)
            {
                if (methodName == "journeysFromTrip" && index == 2 && data[index] is JsonValue destinationId &&
                    TryConvertPositional(destinationId, typeof(string), out var destinationText) && destinationText is string stationId)
                {
                    values[index] = new JsonObject { ["type"] = "station", ["id"] = stationId };
                    continue;
                }
                if (!TryConvertPositional(data[index], parameters[index].ParameterType, out values[index]))
                {
                    canInvoke = false;
                    break;
                }
            }
            if (!canInvoke) continue;

            for (var index = dataCount; index < parameters.Length; index++)
            {
                var parameter = parameters[index];
                if (parameter.ParameterType == typeof(CancellationToken))
                {
                    values[index] = cancellationToken;
                    continue;
                }

                var optionValue = GetOption(options, methodName, parameter.Name ?? string.Empty);
                if (optionValue is not null && TryConvertOption(optionValue, parameter.ParameterType, out values[index]))
                    continue;
                if (parameter.HasDefaultValue)
                {
                    values[index] = parameter.DefaultValue;
                    continue;
                }
                canInvoke = false;
                break;
            }
            if (!canInvoke) continue;

            var invocation = candidate.Invoke(client, values);
            if (invocation is not Task task)
                throw new InvalidOperationException($"Endpoint '{methodName}' did not return a task.");
            await task.ConfigureAwait(false);
            return task.GetType().GetProperty("Result")?.GetValue(task) as JsonNode;
        }

        throw new ArgumentException($"Arguments do not match endpoint '{methodName}'. Check the method's positional arguments and JSON options object.");
    }

    private static JsonNode? ParseArgument(string value)
    {
        if (value.StartsWith('{') || value.StartsWith('['))
            return JsonNode.Parse(value);
        return JsonValue.Create(value);
    }

    private static JsonObject ParseObject(string value, string description) =>
        JsonNode.Parse(value) as JsonObject
        ?? throw new ArgumentException($"The {description} must be a JSON object.");

    private static bool TryConvertPositional(JsonNode? value, Type targetType, out object? converted)
    {
        var nullableType = Nullable.GetUnderlyingType(targetType);
        var type = nullableType ?? targetType;
        if (value is null)
        {
            converted = null;
            return !targetType.IsValueType || nullableType is not null;
        }
        if (type == typeof(JsonObject) && value is JsonObject objectValue)
        {
            converted = objectValue.DeepClone();
            return true;
        }
        if (type == typeof(string))
        {
            if (value is JsonObject station && station["id"] is JsonNode id && station["type"]?.ToString() is "station" or "stop")
            {
                converted = id.ToString();
                return true;
            }
            converted = value.ToString();
            return true;
        }
        return TryConvertOption(value, targetType, out converted);
    }

    private static bool TryConvertOption(JsonNode value, Type targetType, out object? converted)
    {
        var nullableType = Nullable.GetUnderlyingType(targetType);
        var type = nullableType ?? targetType;
        try
        {
            if (type == typeof(JsonObject) && value is JsonObject jsonObject)
            {
                converted = jsonObject.DeepClone();
                return true;
            }
            if (type == typeof(JsonArray) && value is JsonArray jsonArray)
            {
                converted = jsonArray.DeepClone();
                return true;
            }
            if (type == typeof(HafasRequestOptions) && value is JsonObject requestOptions)
            {
                converted = new HafasRequestOptions
                {
                    Language = StringOption(requestOptions, "language"),
                    RoutingMode = StringOption(requestOptions, "routingMode")
                };
                return true;
            }
            if (type == typeof(global::HafasSharp.P.Db.JourneyOptions) && value is JsonObject dbOptions)
            {
                converted = new global::HafasSharp.P.Db.JourneyOptions
                {
                    RoutingMode = StringOption(dbOptions, "routingMode") ?? global::HafasSharp.P.Db.RoutingModes.Realtime,
                    Bike = BoolOption(dbOptions, "bike"),
                    FirstClass = BoolOption(dbOptions, "firstClass"),
                    Age = IntOption(dbOptions, "age"),
                    AgeGroup = StringOption(dbOptions, "ageGroup"),
                    LoyaltyCardId = IntOption(dbOptions, "loyaltyCardId"),
                    Tickets = BoolOption(dbOptions, "tickets"),
                    GenerateUnreliableTicketUrls = BoolOption(dbOptions, "generateUnreliableTicketUrls")
                };
                return true;
            }
            if (type == typeof(IReadOnlyDictionary<string, bool>) && value is JsonObject dictionary)
            {
                converted = dictionary.ToDictionary(item => item.Key, item => item.Value?.GetValue<bool>() ?? false, StringComparer.Ordinal);
                return true;
            }
            if (type == typeof(IReadOnlyList<string>) && value is JsonArray stringArray)
            {
                converted = stringArray.Select(item => item?.ToString() ?? string.Empty).ToArray();
                return true;
            }

            var json = value.ToJsonString();
            if (type == typeof(DateTimeOffset))
            {
                converted = DateTimeOffset.Parse(value.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                return true;
            }
            converted = JsonSerializer.Deserialize(json, type);
            return converted is not null || nullableType is not null;
        }
        catch (Exception exception) when (exception is JsonException or FormatException or InvalidOperationException or OverflowException)
        {
            converted = null;
            return false;
        }
    }

    private static JsonNode? GetOption(JsonObject? options, string methodName, string parameterName)
    {
        if (options is null) return null;
        var normalized = parameterName.ToLowerInvariant();
        var aliases = normalized switch
        {
            "durationminutes" => new[] { "duration", "durationMinutes" },
            "durationseconds" => new[] { "duration", "durationSeconds" },
            "distancemeters" => new[] { "distance", "distanceMeters" },
            "transfertimeminutes" => new[] { "transferTime", "transferTimeMinutes" },
            "contexttoken" => new[] { "earlierThan", "laterThan", "contextToken" },
            "journeyid" when methodName == "radar" => new[] { "tripId", "journeyId" },
            "departure" when methodName == "journeys" => new[] { "departure", "arrival" },
            "maxdurationminutes" => new[] { "maxDuration", "maxDurationMinutes" },
            "maxtransfers" => new[] { "maxTransfers" },
            "fromwhen" => new[] { "fromWhen" },
            "untilwhen" => new[] { "untilWhen" },
            "operatornames" => new[] { "operatorNames" },
            "currentlystoppingat" => new[] { "currentlyStoppingAt" },
            "directionid" => new[] { "direction", "directionId" },
            "onlycurrentlyrunning" => new[] { "onlyCurrentlyRunning" },
            "startwithwalking" => new[] { "startWithWalking" },
            "substops" => new[] { "subStops" },
            "linesofstops" => new[] { "linesOfStops" },
            "dboptions" => new[] { "dbOptions" },
            "requestoptions" => new[] { "requestOptions" },
            "accessibility" => new[] { "accessibility" },
            "from" => new[] { "from" },
            "to" => new[] { "to" },
            _ => new[] { parameterName }
        };

        foreach (var alias in aliases)
            if (options.TryGetPropertyValue(alias, out var value))
            {
                if (methodName == "journeys" && parameterName == "arriveBy" && options.ContainsKey("arrival"))
                    return JsonValue.Create(true);
                if (parameterName == "departure" && methodName == "journeys" && options.ContainsKey("arrival"))
                    return options["arrival"];
                if (parameterName == "contextToken" && options["laterThan"] is JsonNode later) return later;
                if (parameterName == "contextToken" && options["earlierThan"] is JsonNode earlier) return earlier;
                return value;
            }
        if (methodName == "journeys" && parameterName == "arriveBy" && options.ContainsKey("arrival"))
            return JsonValue.Create(true);
        return null;
    }

    private static string? StringOption(JsonObject options, string name) => options[name]?.ToString();
    private static bool BoolOption(JsonObject options, string name) => options[name]?.GetValue<bool>() ?? false;
    private static int? IntOption(JsonObject options, string name) => int.TryParse(options[name]?.ToString(), out var value) ? value : null;

    private const string Usage = "Usage: hafas-client-debug-cli <provider> <method> [arguments] [options-json]\n" +
        "Methods: departures, arrivals, journeys, refreshJourney, journeysFromTrip, locations, stop, nearby, trip, tripsByName, radar, reachableFrom, remarks, lines, serverInfo\n" +
        "Pass endpoint options as a JSON object in the method's final argument position.";
}
