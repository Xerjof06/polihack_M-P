# 🏡 Homie — Agent-Native Real Estate Assistant (Cluj-Napoca)

![Angular 22](https://img.shields.io/badge/Angular-22-DD0031?logo=angular&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![CopilotKit](https://img.shields.io/badge/CopilotKit-AG--UI%20%2F%20A2UI-1F4E43)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)

**Homie** este o aplicație web **Agent-Native** pentru căutarea de chirii și apartamente de cumpărat în **Cluj-Napoca**, construită cu **Angular 22 + `@copilotkit/angular`**, **.NET 10 Clean Architecture**, **AG-UI / A2UI** și **PostgreSQL 16**.

Alături de tine în aplicație stă **Vecinu’** — asistentul AI care îți spune lucrurilor pe nume, ca un vecin care chiar cunoaște cartierul: filtrează apartamentele după atmosferă (*vibe*) sau după o poză de inspirație, verifică determinist dacă prețul e corect, demască „capcanele” ascunse din anunțuri și îți pregătește vizionarea cu aprobare **Human-in-the-Loop (HITL)**.

---

## De ce Homie?

Portalurile clasice de imobiliare sunt construite în jurul filtrelor rigide (mp, etaj, preț) și al intereselor agențiilor. **Homie** întoarce experiența în favoarea chiriașului și a cumpărătorului:

1. **Căutare după vibe & poză de inspirație:** Îi spui lui **Vecinu’** natural ce cauți (*„vreau un apartament luminos și cozy în Gheorgheni, fără mobilă de bunică”*) sau încarci o fotografie cu un interior care îți place. Asistentul extrage etichetele de stil (`cozy`, `scandinavian`, `bright`, `modern`) și filtrează live proprietățile din PostgreSQL.
2. **Matematică deterministă (Zero halucinații pe bani):** **Vecinu’** nu ghicește niciodată cifre din prompt. Prețul/mp raportat la mediana cartierului (`FairPriceService`), ținta realistă de negociere și costurile reale de iarnă sau renovare (`TrueCostService`) sunt calculate exclusiv de servicii deterministe C# în backend.
3. **Detector de capcane (*Red Flags*):** Apartamentele aparent ieftine, dar la etajul 4 fără lift, cu încălzire electrică și bloc neanvelopat primesc automat eticheta `suspicious_red_flags` și o estimare sinceră a facturii de iarnă.
4. **Workspace 70% / Vecinu’ 30%:** Interfața păstrează experiența familiară de portal imobiliar în stânga și un panou lateral ancorat în dreapta (cu chip-uri rapide de rafinare, upload foto și carduri interactive A2UI) — complet sincronizate bidirecțional.
5. **Control uman la acțiuni reale (HITL):** Nicio cerere de vizionare și niciun mesaj de negociere nu pleacă fără acordul tău. **Vecinu’** pregătește un card editabil de confirmare și salvează programarea abia după ce apeși **Aprobă**.

---

## Arhitectură Agent-Native (AG-UI + A2UI + `@copilotkit/angular`)

- **Bidirectional Shared State (`HomieSharedState`):**
  - **UI → Vecinu’:** Comutarea `Chirie / Cumpărare`, mutarea slider-ului de buget, salvarea favoritelor (`♥`) sau respingerea unui apartament (`✕`) actualizează instantaneu starea partajată prin `HttpAgent.setState` și `connectAgentContext`. **Vecinu’** vede imediat ce ai respins și își adaptează recomandările.
  - **Vecinu’ → UI:** Endpoint-ul AG-UI (`POST /api/agent/ag-ui`) transmite live evenimente SSE (`RUN_STARTED`, `STEP_STARTED/FINISHED`, `TOOL_CALL_*`, `STATE_SNAPSHOT`, `CUSTOM` A2UI, `TEXT_MESSAGE_*`, `RUN_FINISHED`) care actualizează panoul din stânga și execută acțiuni frontend înregistrate cu `registerFrontendTool` (`updateFilters`, `focusProperty`, `openComparisonView`, `highlightRedFlags`).
- **A2UI & Quick Refinement Chips:** În loc de pereți de text, **Vecinu’** randează nativ componente declarativ-interactive: `QuickChips`, `FairPriceCard`, `TrueCostCard`, `PropertyComparator` și `ViewingConfirmationForm`.
- **Human-in-the-Loop (`confirmViewingBooking`):** `prepareViewingBooking` + `registerHumanInTheLoop` suspendă salvarea în tabela `viewing_requests` până la validarea explicită a utilizatorului (dată/oră, preț propus și mesaj către proprietar).
- **Fallback determinist automat:** Dacă `OPENAI_API_KEY` lipsește sau API-ul extern nu răspunde, orchestratorul comută transparent pe modul determinist AG-UI, păstrând toate fluxurile funcționale.

```mermaid
flowchart LR
  subgraph Web["web/ — Angular 22 + @copilotkit/angular"]
    WS["70% Workspace\n(Filtre, Grid, Detaliu, Comparație)"]
    AD["30% Vecinu’ (Docked Assistant)\nQuickChips • Photo Upload • A2UI • HITL"]
    CK["CopilotKit + HttpAgent\n(Shared State + Frontend Tools)"]
    WS <--> CK
    AD <--> CK
  end

  subgraph Api["api/ — .NET 10 Clean Architecture"]
    REST["REST Controllers\n/api/properties • /api/neighborhoods • /api/viewings"]
    AGUI["AG-UI SSE Endpoint\nPOST /api/agent/ag-ui"]
    ORCH["VecinuAgentOrchestrator\n& 5 Real Estate Tools"]
    MATH["Deterministic Services\nFairPriceService • TrueCostService"]
    AGUI --> ORCH
    ORCH --> MATH
    REST --> MATH
  end

  DB[("PostgreSQL 16\nneighborhoods\nproperties\nviewing_requests")]
  LLM["OpenAI API\n(Opțional — fallback determinist automat)"]

  CK <-->|"AG-UI SSE Stream"| AGUI
  WS -->|"HTTP/JSON + ETag"| REST
  MATH --> DB
  REST --> DB
  ORCH -.->|"Tool Calling + Vision"| LLM
```

---

## Tech Stack

| Strat | Tehnologii utilizate |
| :--- | :--- |
| **Frontend (`web/`)** | Angular 22 (Standalone Components, `OnPush`, native Signals), TypeScript, ITCSS, Node.js 24+, pnpm |
| **AI & Agent-Native Layer** | `@copilotkit/angular` (`HttpAgent`), AG-UI (SSE Streaming, Bidirectional Shared State, Frontend Tools, HITL), A2UI (Generative UI declarativ), OpenAI API (Tool Calling & Vision — opțional, cu fallback determinist) |
| **Backend (`api/`)** | .NET 10 (`10.0.403`), C#, ASP.NET Core Web API, Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`), Entity Framework Core |
| **Bază de date** | PostgreSQL 16 (migrări automate EF Core + seeding Cluj-Napoca) |
| **Infrastructură & DevOps** | Docker, Docker Compose, GitHub Actions |
| **Testare & Calitate Cod** | xUnit (.NET Domain / Application / API + AG-UI SSE & Golden Evals), Vitest (Angular), ESLint, Stylelint, Prettier, EditorConfig, Gitleaks, scripturi de verificare contracte & structură |

---

## Structura Repository-ului

```text
homie/
├── api/                  # Soluția .NET 10 Clean Architecture + proiecte de teste xUnit
│   ├── src/              # Domain, Application, Infrastructure, Api
│   └── tests/            # Domain.Tests, Application.Tests, Api.Tests
├── web/                  # Aplicația Angular 22 standalone + @copilotkit/angular (Vecinu’)
├── shared/               # Contracte canonice TypeScript + dataset-uri Cluj-Napoca (JSON)
├── scripts/              # Schema SQL PostgreSQL, verificări structură/contracte, hackathon-check
├── docs/                 # Note de arhitectură, DESIGN.md (anti-slop) și ghid demo
├── docker-compose.yml    # PostgreSQL 16 + configurare API
├── global.json           # Versiune fixă .NET 10 SDK
└── .env.example          # Template variabile de mediu
```

---

## Ghid de Pornire Locală

### Cerințe preliminare
- [.NET 10 SDK](https://dotnet.microsoft.com/) (`10.0.403` conform `global.json`)
- [Node.js 24+](https://nodejs.org/) și `pnpm`
- [Docker Desktop](https://www.docker.com/) (pentru PostgreSQL 16)

### 1. Configurare variabile de mediu
```bash
cp .env.example .env
```
*(Opțional)* Completează `OPENAI_API_KEY` în `.env` pentru modul complet LLM + Vision. Fără cheie, **Vecinu’** rulează automat pe orchestratorul determinist AG-UI fără erori.

### 2. Pornire PostgreSQL
```bash
docker compose up -d postgres
```
PostgreSQL pornește pe `localhost:5432`. La prima pornire a backend-ului, migrările EF Core se aplică automat, iar seeder-ul populează cele **7 cartiere** și **28 de apartamente** realiste din Cluj-Napoca.

### 3. Pornire Backend (`api/`)
```bash
dotnet run --project api/src/Homie.Api
```
- API Base URL: `http://localhost:5000`
- Healthcheck PostgreSQL: `GET http://localhost:5000/api/health`
- AG-UI SSE Endpoint: `POST http://localhost:5000/api/agent/ag-ui`

### 4. Pornire Frontend (`web/`)
```bash
pnpm -C web install
pnpm -C web start
```
- App URL: `http://localhost:4200` (proxy `/api` către `http://localhost:5000` via `web/proxy.conf.json`)

---

## Testare & Verificare Calitate

Rulează verificarea completă (build .NET + Angular, linting, formatare, verificare contracte și suitele de teste unitare/integrare/AG-UI):

```powershell
# Windows (PowerShell)
./scripts/hackathon-check.ps1
```

```bash
# Linux / macOS / WSL
./scripts/hackathon-check.sh
```

Comenzi individuale utile:
```bash
dotnet test api/Homie.slnx     # Unit, PostgreSQL Integration, AG-UI SSE & Golden Scenarios
pnpm -C web test               # Vitest (componente A2UI, Signals & CopilotKit sync)
```

---

## Scenariu Demo (3 Minute)

1. **0:00 – 0:45 | Căutare după vibe & poză cu Vecinu’:** În panoul din dreapta, apasă un quick chip (*„Doar centrală proprie”*) sau încarcă o fotografie de interior cozy. **Vecinu’** extrage tag-urile de atmosferă, actualizează grid-ul din stânga cu **Vibe Match %** și elimină automat apartamentele cu mobilă veche (`outdated-furniture`).
2. **0:45 – 1:30 | Sincronizare UI → Agent:** Trage slider-ul de buget la `750 EUR` și apasă `✕` pe un apartament „capcană” (etaj 4 fără lift, încălzire electrică). Starea partajată AG-UI se sincronizează live, iar **Vecinu’** exclude apartamentul și își recalibrează recomandările.
3. **1:30 – 2:15 | Preț corect, Cost real & Comparație:** Întreabă-l pe **Vecinu’** *„E corect prețul și cât mă costă iarna?”* sau selectează 2 favorite cu `+ Compară` și cere *„Compară favoritele”*. Apar cardurile A2UI (`FairPriceCard`, `TrueCostCard`, `PropertyComparator`) cu cifre deterministe și argumente concrete de negociere.
4. **2:15 – 3:00 | Programare vizionare cu HITL:** Cere *„Programează vizionare și propune prețul sugerat”*. **Vecinu’** deschide formularul editabil **Confirmare vizionare (HITL)**; abia după click pe **Aprobă și programează** cererea este salvată în tabela `viewing_requests` din PostgreSQL.