using System.Text.Json;

namespace HafasSharp.Models;

/// <summary>Exposes provider fields that have no dedicated model property.</summary>
public interface IProviderData
{
    /// <summary>Gets extra fields by their original names, or null if no extra fields were supplied.</summary>
    Dictionary<string, JsonElement>? ProviderFields { get; }
}