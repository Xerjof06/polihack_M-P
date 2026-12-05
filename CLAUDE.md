# CLAUDE.md

Before changing code, read and follow the coding guidelines of the side you change:

- `web/` (Angular 22 + CopilotKit): `web/docs/coding-guidelines.md`
- `api/` (.NET 10 + PostgreSQL): `api/docs/coding-guidelines.md`

Core CozyNest invariants:
- **Database:** PostgreSQL ONLY (`CozyNestDbContext` with `Npgsql.EntityFrameworkCore.PostgreSQL`; `InMemory` only in automated tests).
- **Frontend AI / AG-UI:** `@copilotkit/angular` (`@ag-ui/client` + `zod`) ONLY — no NgRx SignalStore or Spartan NG.
- **Deterministic Pricing:** Fair-price, negotiation targets, winter utilities, and renovation estimates are computed deterministically in `CozyNest.Application` (`FairPriceService` and `TrueCostService`).
- **Language:** Code, identifiers, SQL, routes, and comments in English; user-facing UI labels, agent responses, and Cluj-Napoca listings in Romanian.
