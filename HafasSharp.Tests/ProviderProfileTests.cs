using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Lib;
using HafasSharp.P;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class ProviderProfileTests
{
    private static readonly JsonSerializerOptions FixtureJson = new() {Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping};

    [Test]
    public void ShippedProfilesMatchJavaScriptReference()
    {
        var profiles = ReadFixture("provider-profiles.json");
        Assert.That(ProviderProfiles.Names, Is.EquivalentTo(profiles.Select(row => row!["name"]!.GetValue<string>())));

        var differences = new List<string>();
        foreach (var row in profiles.OfType<JsonObject>())
        {
            var name = row["name"]!.GetValue<string>();
            var profile = ProviderProfiles.Create(name);
            var salt = profile.Salt is null ? null : profile.SaltIsHex
                ? Convert.FromHexString(profile.Salt)
                : Encoding.UTF8.GetBytes(profile.Salt);
            var actual = new JsonObject
            {
                ["name"] = profile.ProviderName,
                ["endpoint"] = profile.Endpoint.OriginalString,
                ["locale"] = profile.Locale,
                ["timeZone"] = profile.TimeZoneId,
                ["language"] = profile.Language,
                ["extension"] = profile.Extension,
                ["protocolVersion"] = profile.ProtocolVersion,
                ["client"] = profile.Client.DeepClone(),
                ["authFingerprint"] = JsonFingerprint(profile.Authentication.OrderBy(field => field.Key, StringComparer.Ordinal)
                    .Select(field => new object?[] {field.Key, field.Value})),
                ["productFingerprint"] = JsonFingerprint(profile.Products.Select(product => new object?[]
                    {product.Id, product.Bitmasks, product.IsDefault, product.Mode, product.Name, product.ShortName})),
                ["saltFingerprint"] = salt is null ? null : Fingerprint(salt),
                ["checksum"] = profile.AddChecksum,
                ["micMac"] = profile.AddMicMac,
                ["randomizeUserAgent"] = profile.RandomizeUserAgent,
                ["trip"] = profile.SupportsTripDetails,
                ["radar"] = profile.SupportsRadar,
                ["reachableFrom"] = profile.SupportsReachableFrom,
                ["refreshJourney"] = profile.SupportsRefreshJourney,
                ["refreshJourneyUseOutReconL"] = profile.RefreshJourneyUseOutReconL,
                ["remarks"] = profile.SupportsRemarks,
                ["remarksGetPolyline"] = profile.RemarksGetPolyline,
                ["lines"] = profile.SupportsLines,
                ["journeysFromTrip"] = profile.SupportsJourneysFromTrip,
                ["journeysOutFrwd"] = profile.JourneysOutFrwd,
                ["journeysWalkingSpeed"] = profile.JourneysWalkingSpeed,
                ["departuresGetPasslist"] = profile.DeparturesGetPasslist,
                ["departuresStbFltrEquiv"] = profile.DeparturesStbFltrEquiv
            };

            foreach (var (key, value) in row)
            {
                if (!actual.ContainsKey(key) || !JsonNode.DeepEquals(actual[key], value))
                {
                    differences.Add($"{name}.{key}: expected {value?.ToJsonString() ?? "null"}, got {actual[key]?.ToJsonString() ?? "null"}");
                }
            }
        }

        Assert.That(differences, Is.Empty, string.Join(Environment.NewLine, differences));
    }

    [Test]
    public void HafasErrorCodesMatchJavaScriptReference()
    {
        foreach (var row in ReadFixture("hafas-errors.json").OfType<JsonObject>())
        {
            var code = row["code"]!.GetValue<string>();
            var expectedType = row["kind"]!.GetValue<string>() switch
            {
                "HafasAccessDeniedError" => typeof(HafasAccessDeniedException),
                "HafasInvalidRequestError" => typeof(HafasInvalidRequestException),
                "HafasNotFoundError" => typeof(HafasNotFoundException),
                "HafasServerError" => typeof(HafasServerException),
                "HafasError" => typeof(HafasException),
                var kind => throw new InvalidDataException($"Unknown fixture error type '{kind}'.")
            };

            var error = HafasException.FromCode(code);
            Assert.That(error, Is.TypeOf(expectedType), code);
            Assert.That(error.Message, Is.EqualTo($"{code}: {row["message"]}"), code);
            Assert.That(error.ShouldRetry, Is.EqualTo(row["shouldRetry"]!.GetValue<bool>()), code);
            Assert.That(error.IsCausedByServer, Is.EqualTo(expectedType == typeof(HafasServerException)), code);
        }
    }

    internal static JsonArray ReadFixture(string name) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name)))!.AsArray();

    private static string Fingerprint(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

    private static string JsonFingerprint<T>(T value) => Fingerprint(JsonSerializer.SerializeToUtf8Bytes(value, FixtureJson));
}
