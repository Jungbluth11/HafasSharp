# Read server metadata

Use `ServerInfoAsync` to inspect the endpoint's timetable coverage and HCI version. Start with `versionInfo: true` when you need the version.

```csharp
var info = await client.ServerInfoAsync(
    versionInfo: true,
    cancellationToken: cancellationToken);

Console.WriteLine(info?["hciVersion"]);
Console.WriteLine($"{info?["timetableStart"]} to {info?["timetableEnd"]}");
Console.WriteLine(info?["serverTime"]);
```

Fields can be null when the provider omits them. `hciVersion` reports the server version. The `HafasProfile.ProtocolVersion` property sets the protocol version sent by the client.

## Options

| Method | Result | Options |
| --- | --- | --- |
| `ServerInfoAsync(...)` | `{ hciVersion, timetableStart, timetableEnd, serverTime, realtimeDataUpdatedAt }` | `versionInfo` (true) |
