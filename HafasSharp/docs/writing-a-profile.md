# Write a provider profile

Start with the [provider catalog](../P/readme.md) to check whether the deployment already has a profile. For a new deployment, configure its mgate endpoint, supported methods, local time zone, client identification, authentication, and product masks from the provider's integration details.

```csharp
var profile = new HafasProfile
{
    Endpoint = new Uri("https://transit.example.org/bin/mgate.exe"),
    ProviderName = "example-transit",
    Language = "en",
    Locale = "en",
    TimeZoneId = "Europe/Berlin",
    SupportsLines = false,
    SupportsRemarks = false,
    SupportsRefreshJourney = false,
    SupportsTripDetails = false,
    Products =
    [
        new HafasProduct("bus", [1], true, Mode: "bus", Name: "Bus")
    ]
};

using var customClient = new HafasClient(
    profile, userAgent: "MyTransitApp/1.0 (contact@example.org)");
```

The example shows the profile shape with a placeholder endpoint and product mask. Set `Client`, `Authentication`, and `ProtocolVersion` to the values required by the deployment. Set checksum or MIC/MAC options and the corresponding `Salt` when the endpoint requires signing.

- Use the deployment's actual product masks. Product IDs must be unique, and each product needs at least one positive mask.
- Enable optional methods according to the provider's capabilities. Use `DeparturesGetPasslist` for board stopovers and `DeparturesStbFltrEquiv` for filtering related stations when the deployment supports them.
- Use `TransformRequestBody` for changes to the mgate envelope or `TransformRequest` for changes to the HTTP request. See [request hooks](API.md#shared-options-and-provider-configuration).
- For a profile contributed to HafasSharp, follow the existing provider factories and catalog in [P](../P/readme.md) and add fixture coverage for provider-specific behavior. See [running tests](tests.md).
