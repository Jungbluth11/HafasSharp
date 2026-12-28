using HafasSharp.P;

namespace HafasSharp.Tools.EndpointHciVersion;

/// <summary>Reads and prints the HCI version reported by a provider endpoint.</summary>
public static class Cli
{
    public static Task<int> Main(string[] args) => RunAsync(args);

    public static async Task<int> RunAsync(string[] args, TextWriter? output = null, TextWriter? error = null,
        CancellationToken cancellationToken = default)
    {
        output ??= Console.Out;
        error ??= Console.Error;
        var silent = args.Contains("--silent", StringComparer.Ordinal) || args.Contains("-s", StringComparer.Ordinal);
        var remaining = args.Where(argument => argument is not "--silent" and not "-s").ToArray();
        if (remaining.Contains("--help", StringComparer.Ordinal) || remaining.Contains("-h", StringComparer.Ordinal))
        {
            await output.WriteLineAsync(Usage).ConfigureAwait(false);
            return 0;
        }
        if (remaining.Length != 1)
        {
            await error.WriteLineAsync("Expected exactly one provider name.").ConfigureAwait(false);
            await error.WriteLineAsync(Usage).ConfigureAwait(false);
            return 2;
        }

        try
        {
            var profile = ProviderProfiles.Create(remaining[0]);
            using var client = new global::HafasSharp.HafasClient(profile, "hafas-client-endpoint-hci-version");
            var serverInfo = await client.ServerInfoJsonAsync(cancellationToken: cancellationToken).ConfigureAwait(false) as System.Text.Json.Nodes.JsonObject;
            var version = serverInfo?["hciVersion"]?.ToString();
            if (string.IsNullOrWhiteSpace(version))
                throw new InvalidOperationException("Invalid or unexpected server response: HCI version is missing.");

            await output.WriteLineAsync(silent
                ? version
                : $"{version} reported as the endpoint version ✔︎").ConfigureAwait(false);
            return 0;
        }
        catch (Exception exception)
        {
            await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
            return 1;
        }
    }

    private const string Usage = "Usage: hafas-client-endpoint-hci-version <provider> [options]\n" +
        "Options:\n  -h, --help    Show this help\n  -s, --silent  Print only the reported HCI version\n" +
        "Example:\n  hafas-client-endpoint-hci-version oebb";
}
