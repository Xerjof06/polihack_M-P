# 📘 Ghid de Arhitectură — CozyNest (`api/` + `web/`)

Acest ghid explică structura proiectului **CozyNest** (Clean Architecture `.NET 10 + PostgreSQL` în `api/` și `Angular 22 + CopilotKit` în `web/`).

---

## 1. Imaginea de ansamblu

| Parte | Rol | Unde e în proiect |
| --- | --- | --- |
| **Frontend (Angular 22 + CopilotKit)** | Workspace 70% + Asistent lateral 30% inspirat din eMAG `izi`, Signal API | `web/` |
| **Backend (.NET 10 + PostgreSQL)** | Domeniu imobiliar, matematică deterministă, EF Core + Npgsql, server AG-UI SSE | `api/` |
| **Contracte & Dataset-uri** | Contracte canonice TypeScript și date inițiale pentru Cluj-Napoca (7 cartiere, 28 locuințe) | `shared/` |
| **Scripturi** | Inițializare PostgreSQL și verificări pre-push | `scripts/` |

---

## 2. Structura Backend (`api/CozyNest.slnx`)

- `api/src/CozyNest.Domain/`: entități de domeniu (`Neighborhood`, `PropertyListing`, `ViewingRequest`) și constante (`ListingModes`, `HeatingTypes`, `FairPriceVerdicts`, `ViewingStatuses`), fără dependențe externe.
- `api/src/CozyNest.Application/`: servicii deterministe (`FairPriceService`, `TrueCostService`), servicii CRUD/filtrare (`PropertyService`, `NeighborhoodService`, `ViewingService`) și orchestrator AG-UI/A2UI (`CozyNestAgentOrchestrator`, `CozyNestAgentTools`).
- `api/src/CozyNest.Infrastructure/`: `CozyNestDbContext` (PostgreSQL + EF Core), migrări, `CozyNestDbSeeder`, repository-uri și `OpenAiAgentLlmClient`.
- `api/src/CozyNest.Api/`: controllere (`HealthController`, `PropertiesController`, `NeighborhoodsController`, `ViewingsController`, `AgentController` pentru `/api/agent/ag-ui`), logare JSON și mapare `application/problem+json`.

---

## 3. Structura Frontend (`web/`)

- `web/src/app/ui/`: componente UI generice (`cn-button`, `cn-card`, `cn-notice`, `cn-skeleton`, `cn-skiplink`, `cn-stat`, `cn-status`, `cn-top-progress`, `cn-announcer`), izolate complet.
- `web/src/app/core/`: servicii HTTP (`CnPropertiesApiService`, `CnViewingsApiService`, `CnHealthApiService`), layout `CnRootComponent` și modele `core.models.ts`.
- `web/src/app/features/explore/`: `CnExplorePage` (70% workspace cu filtre/grid/detaliu/comparație + 30% `CnAssistantDockView` conectat prin `@copilotkit/angular` cu AG-UI shared state, quick chips, upload poză de inspirație și HITL confirmare vizionare).
- `web/src/styles/`: straturi ITCSS (`1-settings` → `7-utilities`) cu tema caldă CozyNest și clase BEM `.cn...`.

---

## 4. Verificare înainte de push

```bash
# Windows:
./scripts/hackathon-check.ps1

# Linux / macOS:
./scripts/hackathon-check.sh
```
