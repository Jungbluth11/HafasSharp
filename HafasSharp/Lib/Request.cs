using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Lib;

/// <summary>Reads and validates mgate response envelopes.</summary>
public static class Request
{
    /// <summary>Returns the built-in <c>ServiceResponse</c> model for this operation.</summary>
    public static ServiceResponse? ParseResponse(JsonNode root, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? payload = ParseResponseJson(root);

        return payload is null ? null : new ServiceResponse(payload.Deserialize<JsonElement>());
    }

    /// <summary>Validates an mgate envelope and returns its first service result.</summary>
    /// <param name="root">The complete mgate response.</param>
    /// <returns>A copy of the first service's <c>res</c> payload, or <see langword="null" /> if it is absent.</returns>
    /// <exception cref="HafasException">The envelope is invalid or the service returned an error.</exception>
    public static JsonNode? ParseResponseJson(JsonNode root)
    {
        ArgumentNullException.ThrowIfNull(root);
        JsonObject? envelope = root as JsonObject;
        string? error = ReadString(envelope?["err"]);
        string? responseId = ReadString(envelope?["id"]);
        string? envelopeMessage = ReadString(envelope?["errTxt"]);
        string fallbackMessage = string.IsNullOrEmpty(envelopeMessage) ? "unknown error" : envelopeMessage;

        if (!string.IsNullOrEmpty(error) && error != "OK")
        {
            throw HafasException.FromCode(error, fallbackMessage, responseId,
                envelopeMessage, ReadString(envelope?["errTxtOut"]));
        }

        if (envelope?["svcResL"] is not JsonArray services || services.Count == 0 || services[0] is not JsonObject service)
        {
            throw new HafasException("invalid/unsupported response structure", hafasResponseId: responseId);
        }

        error = ReadString(service["err"]);

        if (error != "OK")
        {
            string? serviceMessage = ReadString(service["errTxt"]);

            if (!string.IsNullOrEmpty(error))
            {
                throw HafasException.FromCode(error, fallbackMessage, responseId,
                    serviceMessage, ReadString(service["errTxtOut"]));
            }

            throw new HafasException(fallbackMessage, hafasResponseId: responseId, hafasMessage: serviceMessage,
                hafasDescription: ReadString(service["errTxtOut"]));
        }

        return service["res"]?.DeepClone();
    }

    private static string? ReadString(JsonNode? value)
    {
        return value?.ToString();
    }
}