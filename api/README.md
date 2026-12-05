# CozyNest Real Estate Agent API

ASP.NET Core API on .NET 10 structured with Clean Architecture (`CozyNest.slnx`) and PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL`).

## Coding guidelines

Every change under `api/` follows [docs/coding-guidelines.md](docs/coding-guidelines.md).

## Solution projects

- `src/CozyNest.Domain`: real estate domain entities (`Neighborhood`, `PropertyListing`, `ViewingRequest`) and constants.
- `src/CozyNest.Application`: deterministic `FairPriceService` and `TrueCostService`, property/neighborhood/viewing services, AG-UI/A2UI `CozyNestAgentOrchestrator`, DTO contracts, `Outcome<T>` / `ErrorCode` refusals.
- `src/CozyNest.Infrastructure`: PostgreSQL `CozyNestDbContext`, migrations, `CozyNestDbSeeder`, repositories, DB health probe, OpenAI tool-calling adapter (`OpenAiAgentLlmClient`).
- `src/CozyNest.Api`: HTTP controllers (`HealthController`, `PropertiesController`, `NeighborhoodsController`, `ViewingsController`, `AgentController`), JSON console logging, `X-Correlation-Id` middleware, ETag caching, `application/problem+json` error mapping.

## Verification

```bash
dotnet build api/CozyNest.slnx
dotnet test api/CozyNest.slnx
dotnet format api/CozyNest.slnx --verify-no-changes
```
