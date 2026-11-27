# 📘 Ghid pentru Începători – Structura `api/` + `web/`

Acest ghid explică structura proiectului după reorganizarea pe modelul Clean Architecture (`api/`) și Angular modular cu ITCSS (`web/`).

---

## 1. Imaginea de ansamblu

| Parte | Rol | Unde e în proiect |
| --- | --- | --- |
| **Frontend (Angular 22 + pnpm)** | Interfața Dark Cockpit, Reactive Forms, componente UI izolate | `web/` |
| **Backend (.NET 10 Clean Architecture)** | Domeniu, orchestrare MCP, infrastructură dataset/OpenAI, controllere | `api/` |
| **Contractul (DTO)** | Forma comună request/response între C# și TypeScript | `api/src/Bmw.Application/Diagnostics/` + `web/src/app/core/models/core.models.ts` |
| **Mock-ul JSON** | Răspuns simulat pentru `LOCAL MOCK (Offline)` | `web/public/mocks/sample-response.json` |
| **Dataset-urile MCP** | Date telemetrie CarData și bază de cunoștințe Release Notes | `shared/datasets/` |
| **Testele** | xUnit (Domain, Application, API + Layering) & Vitest | `api/tests/` și `web/src/test/` |

---

## 2. Structura Backend (`api/Bmw.slnx`)

- `api/src/Bmw.Domain/`: entități de domeniu (`CarDataVehicleProfile`, `KnowledgeBaseArticle`) și value objects (`RegionalBackendStatus`), fără dependențe externe.
- `api/src/Bmw.Application/`: DTO-uri, erori (`ErrorCode`, `Outcome<T>`, `Refusal`), unelte MCP (`BmwMcpToolbox`) și orchestrarea (`DiagnosticsService`, `HealthService`).
- `api/src/Bmw.Infrastructure/`: încărcarea dataset-urilor JSON (`JsonCarDataDatasetProvider`, `JsonKnowledgeBaseProvider`), probe de health și clientul OpenAI (`OpenAiCompletionClient`).
- `api/src/Bmw.Api/`: controllere (`HealthController`, `AiController`, `TelemetryController`), logare JSON (`JsonLogConsoleFormatter`), `RequestCorrelationMiddleware` (`X-Correlation-Id`), `EntityTag` caching (`304`) și mapare erori `application/problem+json`.

---

## 3. Structura Frontend (`web/`)

- `web/src/app/ui/`: componente UI generice (`bmw-button`, `bmw-stat`, `bmw-status`, `bmw-notice`, `bmw-skeleton`, `bmw-top-progress`, `bmw-skiplink`, `bmw-announcer`, `bmw-card`), fără importuri din `core/`, `shared/` sau `features/`.
- `web/src/app/core/`: servicii globale (`BmwDataModeService`, `BmwErrorHandlerService`, `BmwHealthApiService`), interceptor `correlationIdInterceptor`, layout `BmwRootComponent` și modele DTO.
- `web/src/app/shared/`: directive (`bmwFocusFirstInvalid`) și constante partajate.
- `web/src/app/features/dashboard/`: pagina smart `BmwDashboardPage` și view-urile `BmwScenarioControlsView` (Reactive Form) + `BmwDiagnosisPanelView` (2 coloane: rezumat + acțiuni / trace MCP + tichet dealer).
- `web/src/styles/`: straturi ITCSS (`1-settings` → `7-utilities`) cu tema BMW Dark Cockpit și clase BEM `bmw...`.

---

## 4. Verificare înainte de push

```bash
# Windows:
./scripts/hackathon-check.ps1

# Linux / macOS:
./scripts/hackathon-check.sh
```
