using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

internal sealed class FacilityValueConverter : JsonConverter<FacilityValue>
{
    public override FacilityValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.True or JsonTokenType.False => new(reader.GetBoolean(), null),
            JsonTokenType.String => new(null, reader.GetString()),
            _ => throw new JsonException("Expected a facility flag or description.")
        };
    }

    public override void Write(Utf8JsonWriter writer, FacilityValue value, JsonSerializerOptions options)
    {
        if (value.Available is bool available)
        {
            writer.WriteBooleanValue(available);

            return;
        }

        writer.WriteStringValue(value.Description);
    }
}