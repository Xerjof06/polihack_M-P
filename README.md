# 🏎️ PoliHack x BMW TechWorks — Connected Services Doctor (Angular 22 + .NET 10)

Monorepo organizat pe arhitectură modulară inspirată din `cstce-global-platform`:
- **`api/`**: .NET 10 Clean Architecture în 4 proiecte (`Bmw.Domain`, `Bmw.Application`, `Bmw.Infrastructure`, `Bmw.Api`) + 3 proiecte de teste xUnit (`Bmw.Domain.Tests`, `Bmw.Application.Tests`, `Bmw.Api.Tests`).
- **`web/`**: Angular 22 standalone (`OnPush`, Signal API, Reactive Forms), ITCSS Dark Cockpit theme, design system `ui/` separat de `core/`, `shared/` și `features/`, ESLint import boundaries, Stylelint BEM + token enforcement și Prettier.
- **`shared/`**: Dataset-uri comune (`cardata-telemetry.json`, `bmw-knowledge-base.json`) și ghid de contracte DTO.
- **`scripts/`**: Scripturi de verificare structură, contracte și check complet pre-push.

> 📘 Vezi regulile de cod în [CLAUDE.md](CLAUDE.md), [api/docs/coding-guidelines.md](api/docs/coding-guidelines.md) și [web/docs/coding-guidelines.md](web/docs/coding-guidelines.md).

---

## ⚡ Quick Start

### 1. Backend (.NET 10 Clean Architecture)

```bash
dotnet run --project api/src/Bmw.Api
```

- **API URL:** `http://localhost:5000` | **OpenAPI:** `http://localhost:5000/openapi/v1.json` (în Development)
- **Endpoints:**
  - `GET /api/health` — stare aplicație + probe dataset-uri (`Cache-Control: no-store`)
  - `POST /api/ai/analyze` — diagnoză Connected Services Doctor (OpenAI tool calling + fallback determinist MCP + răspunsuri `application/problem+json` la validare/refuzuri)
  - `GET /api/telemetry/vehicles` & `GET /api/telemetry/knowledge` — profiluri CarData și articole KB cu ETag SHA-256 (`304 Not Modified`)
- **OpenAI Key (Opțional):** Setează în `api/src/Bmw.Api/appsettings.Development.json` (copiat din `.template.json`). Fără cheie, orchestratorul rulează automat cele 4 unelte MCP locale în modul fallback determinist.

### 2. Frontend (Angular 22 + pnpm)

```bash
pnpm -C web install
pnpm -C web start
```

- **App URL:** `http://localhost:4200` (proxy `/api` către `http://localhost:5000` prin `web/proxy.conf.json`)
- **Mod Date:** Comutator în header între `LOCAL MOCK (Offline)` și `LIVE C# BACKEND`, cu captare automată a header-ului `X-Correlation-Id` și fallback pe mock la erori de conectivitate.

---

## 🏗️ Arhitectură & Funcționalități cheie

### Backend (`api/`)
- **Clean Architecture (`Bmw.slnx`)**: dependențele merg strict spre interior (`Api` → `Application` + `Infrastructure` → `Domain`), verificat automat prin teste de layering (`LayeringTests`).
- **Analiză strictă la compilare (`Directory.Build.props`)**: `TreatWarningsAsErrors`, `AnalysisLevel=latest-recommended`, `EnforceCodeStyleInBuild`.
- **Observability**: `JsonLogConsoleFormatter` (listă închisă de câmpuri JSON, fără `Exception.Message` sau secrete) + `RequestCorrelationMiddleware` (`X-Correlation-Id` generat pe fiecare request).
- **Error Responses (`application/problem+json`)**: `Outcome<T>`, `Refusal`, `ErrorCode`, `ValidationRefusals` și `OutcomeResults`.
- **ETag Caching**: `EntityTag.Compute` pe endpoint-urile de telemetrie.

### Frontend (`web/`)
- **ITCSS Dark Cockpit (`web/src/styles/`)**: straturi `1-settings` → `7-utilities` cu token-uri CSS/SCSS și clase BEM `bmw...`.
- **Librărie UI (`web/src/app/ui/`)**: componente standalone `OnPush` pe Signal API (`bmw-stat`, `bmw-status`, `bmw-button`, `bmw-notice`, `bmw-skeleton`, `bmw-top-progress`, `bmw-skiplink`, `bmw-announcer`, `bmw-card`), izolate complet de `core/`, `shared/` și `features/`.
- **Pagină & View-uri (`features/dashboard/`)**: smart container `BmwDashboardPage` + Reactive Form (`BmwScenarioControlsView` cu `bmwFocusFirstInvalid`) + panou de diagnoză pe 2 coloane (`BmwDiagnosisPanelView`: rezumat + acțiuni în stânga, trace MCP animat + tichet dealer în dreapta).

---

## 🧪 Comenzi de verificare

```bash
# Windows:
./scripts/hackathon-check.ps1

# Linux / macOS:
./scripts/hackathon-check.sh
```

Individual:
```bash
node scripts/verify-structure.mjs
node scripts/verify-contracts.mjs
dotnet test api/Bmw.slnx
dotnet format api/Bmw.slnx --verify-no-changes
pnpm -C web format:check
pnpm -C web lint
pnpm -C web typecheck
pnpm -C web test
pnpm -C web build
```
