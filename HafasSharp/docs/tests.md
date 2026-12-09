# Run the tests

From the repository root, run the NUnit suite with the .NET SDK.

```powershell
dotnet test HafasSharp.Tests/HafasSharp.Tests.csproj
```

The tests use local JSON fixtures and a stub HTTP handler. They cover provider definitions, request payloads, response parsing, and HAFAS error codes without making live endpoint requests.

| File | Coverage |
| --- | --- |
| [ProviderProfileTests.cs](../../HafasSharp.Tests/ProviderProfileTests.cs) | Built-in profiles and their product definitions |
| [ProviderRequestTests.cs](../../HafasSharp.Tests/ProviderRequestTests.cs) | Client requests, response parsing, and provider-specific behavior |
| [ParserAndFormatterTests.cs](../../HafasSharp.Tests/ParserAndFormatterTests.cs) | Shared parsing and formatting of HAFAS data |
| [Fixtures](../../HafasSharp.Tests/Fixtures) | Local input and expected data for fixture-based tests |

To inspect how a local response fixture is parsed, use the [FixtureCompare tool](../../README.md#command-line-tools).
