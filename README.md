# 🏡 CozyNest — Agent-Native Real Estate Assistant (Cluj-Napoca)

**CozyNest** este o aplicație web **Agent-Native** pentru căutarea de chirii și apartamente de cumpărat în **Cluj-Napoca**, construită cu **Angular 22 + `@copilotkit/angular`**, **.NET 10 Clean Architecture**, **AG-UI / A2UI** și **PostgreSQL**.

În locul filtrelor rigide clasice, CozyNest combină **căutarea după atmosferă (*vibe*) și fotografie de inspirație** cu **calcule deterministe de preț corect (*Fair-Price*)**, **cost real lunar / de renovare (*True Cost*)**, **detectarea capcanelor ascunse (*Red Flags*)** și **programarea vizionărilor cu aprobare Human-in-the-Loop (HITL)**.

---

## ✨ Ce problemă rezolvă CozyNest?

1. **Căutare după vibe & fotografie de inspirație:** Utilizatorul poate scrie natural (*„vreau un apartament luminos și cozy în Gheorgheni, fără mobilă de bunică”*) sau poate încărca o poză de interior; agentul extrage tag-urile de vibe (`cozy`, `scandinavian`, `bright`, `modern`) și filtrează live proprietățile din PostgreSQL.
2. **Matematică deterministă (Zero halucinații LLM):** Prețul pe mp față de mediana cartierului (`FairPriceService`), ținta de negociere și costurile reale de iarnă sau renovare (`TrueCostService`) sunt calculate exclusiv de servicii deterministe C# în `api/`.
3. **Transparență împotriva capcanelor:** Apartamentele aparent ieftine la etajul 4 fără lift, cu încălzire electrică și fără termoizolație sunt etichetate automat cu `suspicious_red_flags` și evidențiate vizual.
4. **Experiență 70% Workspace / 30% Docked Assistant (inspirată din eMAG `izi`):** Panoul lateral CopilotKit oferă chip-uri rapide de rafinare, carduri A2UI inline și sincronizare bidirecțională cu filtrele manuale, favoritele și respingerile (`✕`).

---

## 🧠 Arhitectură Agent-Native (AG-UI + A2UI + `@copilotkit/angular`)

- **Bidirectional Shared State (`CozyNestSharedState`):**
  - **UI → Agent:** Modificarea modului (`Chirie / Cumpărare`), glisarea bugetului, marcarea favoritelor (`♥`) sau respingerea unei proprietăți (`✕`) sincronizează instantaneu starea către agent prin `HttpAgent.setState` și `connectAgentContext`.
  - **Agent → UI:** Serverul AG-UI (`POST /api/agent/ag-ui`) emite evenimente SSE (`RUN_STARTED`, `STEP_STARTED/FINISHED`, `TOOL_CALL_*`, `STATE_SNAPSHOT`, `CUSTOM` A2UI, `TEXT_MESSAGE_*`, `RUN_FINISHED`) care actualizează live panoul din stânga și declanșează acțiuni frontend înregistrate cu `registerFrontendTool` (`updateFilters`, `focusProperty`, `openComparisonView`, `highlightRedFlags`).
- **A2UI & Quick Refinement Chips:** Agentul emite payload-uri structurate (`QuickChips`, `FairPriceCard`, `TrueCostCard`, `PropertyComparator`, `ViewingConfirmationForm`) randate nativ în Angular.
- **Human-in-the-Loop (HITL):** Înainte de a salva o programare în PostgreSQL (`viewing_requests`), `prepareViewingBooking` + `registerHumanInTheLoop` (`confirmViewingBooking`) prezintă utilizatorului un formular editabil cu data/ora, prețul negociat și mesajul către proprietar.

```mermaid
flowchart LR
  subgraph Web["web/ — Angular 22 + @copilotkit/angular"]
    WS["70% Workspace\n(Filtre, Grid, Detaliu, Comparație)"]
    AD["30% Docked Assistant (izi-style)\nQuickChips • Photo Upload • A2UI • HITL"]
    CK["CopilotKit + HttpAgent\n(Shared State + Frontend Tools)"]
    WS <--> CK
    AD <--> CK
  end

  subgraph Api["api/ — .NET 10 Clean Architecture"]
    REST["REST Controllers\n/api/properties • /api/neighborhoods • /api/viewings"]
    AGUI["AG-UI SSE Endpoint\nPOST /api/agent/ag-ui"]
    ORCH["CozyNestAgentOrchestrator\n& 5 CozyNest Tools"]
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

## 📁 Structura Repository-ului

- **`api/`** — Soluția .NET 10 (`CozyNest.slnx`) în 4 proiecte (`CozyNest.Domain`, `CozyNest.Application`, `CozyNest.Infrastructure`, `CozyNest.Api`) + 3 proiecte de teste xUnit (`CozyNest.Domain.Tests`, `CozyNest.Application.Tests`, `CozyNest.Api.Tests`).
- **`web/`** — Aplicația Angular 22 standalone (`OnPush`, native Signals, `@copilotkit/angular`, ITCSS warm theme, ESLint, Stylelint, Prettier, Vitest).
- **`shared/`** — Contractele canonice (`shared/contracts/cozynest-contracts.ts`) și dataset-urile inițiale pentru Cluj-Napoca (`cluj-neighborhoods.json`, `cluj-properties.json`).
- **`scripts/`** — Schema SQL PostgreSQL (`init-postgres.sql`) și scripturi de verificare (`verify-structure.mjs`, `verify-contracts.mjs`, `hackathon-check.ps1`, `hackathon-check.sh`).
- **`docs/`** — Ghiduri de arhitectură și demo.
- **`docker-compose.yml`** — Configurație PostgreSQL 16 + API containerizat.

---

## 🚀 Ghid de Pornire Locală

### Cerințe preliminare
- [.NET 10 SDK](https://dotnet.microsoft.com/) (`10.0.403` conform `global.json`)
- [Node.js 24+](https://nodejs.org/) și `pnpm` (`12.x`)
- [Docker Desktop](https://www.docker.com/) (pentru PostgreSQL 16)

### 1. Configurare variabile de mediu
```bash
cp .env.example .env
```
*(Opțional)* Setează `OPENAI_API_KEY` în `.env`. Dacă lipsește, backend-ul rulează automat pe orchestratorul determinist AG-UI fără erori.

### 2. Pornire PostgreSQL (cu schema inițială)
```bash
docker compose up -d postgres
```
PostgreSQL pornește pe `localhost:5432` cu baza de date `cozynest`, iar `CozyNestDbSeeder` aplică automat migrările EF Core și populează cele **7 cartiere** și **28 de apartamente** din Cluj-Napoca la prima pornire a API-ului.

### 3. Pornire Backend (`api/`)
```bash
dotnet run --project api/src/CozyNest.Api
```
- API URL: `http://localhost:5000`
- Healthcheck PostgreSQL: `GET http://localhost:5000/api/health`
- AG-UI SSE Endpoint: `POST http://localhost:5000/api/agent/ag-ui`

### 4. Pornire Frontend (`web/`)
```bash
pnpm -C web install
pnpm -C web start
```
- App URL: `http://localhost:4200` (proxy `/api` către `http://localhost:5000` via `web/proxy.conf.json`)

### 5. Verificare completă (Build, Lint, Tests, Format)
```powershell
./scripts/hackathon-check.ps1
```

---

## 🎤 Scenariu Demo de Hackathon (3 Minute)

1. **0:00 – 0:45 | Vibe Search & Poză de Inspirație:** În asistentul din dreapta (`CozyNest Agent`), apasă pe un quick chip (*„Doar centrală proprie”*) sau încarcă o fotografie de interior cozy. Agentul extrage vibe tags și actualizează lista din stânga cu procentul **Vibe Match %**, eliminând automat apartamentele cu mobilă veche (`outdated-furniture`).
2. **0:45 – 1:30 | Sincronizare UI → Agent:** Trage sliderul de buget la `750 EUR` și apasă `✕` pentru a respinge un apartament „capcană” (etaj 4 fără lift, încălzire electrică). Starea partajată AG-UI se actualizează imediat astfel încât agentul ține cont de preferințe și excluderi.
3. **1:30 – 2:15 | Fair-Price, True Cost & Comparație:** Întreabă agentul *„Analizează prețul și costurile de iarnă”* sau marchează 2 favorite cu `+ Compară` și cere *„Compară favoritele”*. Vezi verdictul determinist, argumentul de negociere și diferența de factură de iarnă.
4. **2:15 – 3:00 | Programare Vizionare cu HITL:** Cere *„Programează vizionare”*. Agentul deschide cardul editabil **Confirmare vizionare (HITL)** cu prețul de negociere sugerat și mesajul pre-redactat; după aprobare (`Aprobă și programează`), vizionarea se salvează în tabelul `viewing_requests` din PostgreSQL.
