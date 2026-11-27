# BMW TechWorks Copilot API

ASP.NET Core API on .NET 10 structured with Clean Architecture (`Bmw.slnx`).

## Coding guidelines

Every change under `api/` follows [docs/coding-guidelines.md](docs/coding-guidelines.md).

## Solution projects

- `src/Bmw.Domain`: CarData telemetry and knowledge base entities + domain value objects.
- `src/Bmw.Application`: MCP toolbox, diagnostics orchestration, DTO contracts, `Outcome<T>` / `ErrorCode` refusals.
- `src/Bmw.Infrastructure`: JSON dataset providers, dataset health probe, OpenAI tool-calling adapter.
- `src/Bmw.Api`: HTTP controllers (`HealthController`, `AiController`, `TelemetryController`), JSON console logging, `X-Correlation-Id` middleware, ETag caching, `application/problem+json` error mapping.

## Verification

```bash
dotnet build api/Bmw.slnx
dotnet test api/Bmw.slnx
dotnet format api/Bmw.slnx --verify-no-changes
```
