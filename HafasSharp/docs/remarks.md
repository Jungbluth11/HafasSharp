# Find service notices

Use `RemarksAsync` to retrieve provider notices for a time window. Check `client.Profile.SupportsRemarks` when selecting a profile for this query.

```csharp
if (client.Profile.SupportsRemarks)
{
    var now = DateTimeOffset.Now;
    var result = await client.RemarksAsync(
        from: now,
        to: now.AddHours(6),
        results: 20,
        cancellationToken: cancellationToken);

    Console.WriteLine(result?["remarks"]);
}
```

The result contains `remarks` and `realtimeDataUpdatedAt`. Notices can include a summary, text, and references to affected route segments or events when provided. For notices attached to specific journeys or board entries, read the `remarks` field on those results.

## Options

| Method | Result | Options |
| --- | --- | --- |
| `RemarksAsync(...)` | `{ remarks, realtimeDataUpdatedAt }` | `from` (current time), `to` (null), `results` (100), `polylines` (false), `products` |
