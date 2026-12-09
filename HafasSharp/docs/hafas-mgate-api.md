# HAFAS mgate requests

HafasSharp sends JSON over HTTP POST to the profile's mobile HAFAS endpoint. The envelope contains the profile's `client` and `auth` objects, a `lang` value, optional `ver` and `ext`, and a `svcReqL` array of service requests. Each request specifies the mgate method in `meth` and its arguments in `req`.

Most applications can use the [endpoint methods](API.md#endpoints), which construct payloads and parse provider responses. To send a service payload directly, pass a fresh `JsonObject` to `SendAsync`.

```csharp
var raw = await client.SendAsync(
    "ServerInfo",
    new JsonObject { ["getVersionInfo"] = true },
    cancellationToken: cancellationToken);

Console.WriteLine(raw?["fpB"]);
```

`SendAsync` returns the first service result's `res` payload, with shared references resolved where applicable. The raw `fpB` field becomes `timetableStart` in [the parsed server info result](server-info.md). The profile's authentication settings and [request hooks](API.md#shared-options-and-provider-configuration) apply to direct calls as well.

`SendAsync(string method, JsonObject request, bool includePolylineEncoding = false, ...)` accepts `includePolylineEncoding: true` to add `cfg.polyEnc = "GPA"` and parse polyline references.
