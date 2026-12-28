using System.Text.Json;

namespace HafasSharp;

internal static class StructResult
{
    internal static readonly JsonSerializerOptions Options = new() {IncludeFields = true, PropertyNameCaseInsensitive = true};
}