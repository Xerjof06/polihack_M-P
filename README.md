# 🏎️ PoliHack x BMW TechWorks - Starter Kit (Angular 18 + .NET 8)

Monorepo pregătit pentru hackathon: elimină timpul pierdut pe setup (CORS, structură, hărți, AI, contracte DTO și teste) și garantează un demo 100% rezistent la erori (fail-safe).

> 📘 **Ești începător?** Citește [docs/GHID_INCEPATORI.md](docs/GHID_INCEPATORI.md) – fiecare fișier explicat, cum adaptezi proiectul la o temă nouă și cum împărțiți munca în echipă.

---

## ⚡ Quick Start (Pornire Rapidă)

### 1. Backend (ASP.NET Core 8 Minimal API)
```bash
cd server/src/Api
dotnet run
```
* **API URL:** `http://localhost:5000` | **Swagger UI:** `http://localhost:5000/swagger` | **Health:** `/api/health`
* **OpenAI Key (Opțional):** Pune cheia în `server/src/Api/appsettings.Development.json` (copiază din `.template.json`). Fără cheie, backend-ul returnează automat un **răspuns de Fallback determinist** (nu blochează demo-ul!).

### 2. Frontend (Angular 18 Standalone)
```bash
cd client
npm install && npm start
```
* **App URL:** `http://localhost:4200`
* **Mod Mock vs Live:** Comutator dedicat în bara de sus (`LOCAL MOCK` vs `LIVE C# BACKEND`). Dacă backend-ul pică, Angular face fallback automat pe mock-ul local (`sample-response.json`).

*(Alternativ, rulează totul prin containere cu `docker compose up --build`).*

---

## 🎮 Ghid de Utilizare a Aplicației

1. **Dashboard Cockpit:** Carduri telemetrice KPI în timp real (`BMW i4 eDrive40`, nivel baterie SoC, consum mediu în kWh/100km).
2. **Simulare Scenariu & Slider Baterie:** Ajustează nivelul bateriei (10% - 100%) și scenariul de traseu, apoi apasă **„Rulează Analiza AI”**.
3. **Hartă Interactivă Leaflet (`app-map-container`):** Vizualizează ruta optimizată, punctul de start, stațiile de încărcare ultra-fast (Ionity 350 kW) și destinația, cu polilinii și pop-up-uri interactive.
4. **Copilot AI Drawer (`app-ai-drawer`):** Afișează nivelul de risc (`OPTIMAL`, `WARNING`, `CRITICAL`), rezumatul generat de LLM și lista de acțiuni recomandate ordonate pe priorități (`HIGH`, `MEDIUM`, `LOW`).
5. **Fail-Safe Demo Mode:** La jurizare, dacă Wi-Fi-ul e instabil, comută pe `LOCAL MOCK` — interfața funcționează identic fără conexiune externă.

---

## 🏗️ Cum se Construiesc Lucrurile (Ghid de Dezvoltare)

### Regula Primelor 60 de Minute (Contract Freeze)
* **Pasul 1:** Stabiliți scenariul demo de 3 minute și vehiculul BMW țintă.
* **Pasul 2:** Actualizați simultan contractele DTO în:
  * **Backend C#:** `server/src/Api/Models/AiContracts.cs`
  * **Frontend TS:** `client/src/app/core/models/api.models.ts`
  * **Mock JSON:** `client/src/assets/mocks/sample-response.json`
* **Pasul 3:** Rulați `node scripts/verify-contracts.mjs`. Dacă e verde, Frontend-ul lucrează 100% pe mock-uri, iar Backend-ul pe logica C#.

### Extindere Backend (.NET 8 Minimal API)
* **Adăugare Endpoint:** Adaugă o clasă în `server/src/Api/Endpoints/` și mapeaz-o în `Program.cs` (`app.MapGroup("/api/...")`).
* **Prompt & Logică AI:** Personalizează `systemPrompt` și schema JSON cerută de la LLM în `server/src/Api/Services/OpenAiService.cs`.
* **Dataset-uri:** Folosește datele din `shared/datasets/` (`bmw-fleet-specs.json`, `ro-charging-stations.json`).

### Extindere Frontend (Angular 18 Standalone)
* **Componente noi:** Creează-le în `client/src/app/features/` și configurează ruta în `app.routes.ts`.
* **Componente Reutilizabile:** Folosește `<app-stat-card>`, `<app-map-container>` și `<app-ai-drawer>`.
* **Stilizare BMW Dark Cockpit:** Folosește variabilele CSS din `client/src/styles.scss` (`--bmw-blue`, `--bg-card`, etc.).
* **Production Build:** `cd client && npm run build` (generează bundle optimizat în `dist/`).

---

## 🧪 Cum se Testează (Testing Guide)

### 1. Verificare Rapidă Pre-Push (All-in-One)
Înainte de orice commit sau push, rulează scriptul complet de verificare:
```bash
# Windows (PowerShell):
./scripts/hackathon-check.ps1

# Linux / macOS (Bash):
./scripts/hackathon-check.sh
```
*Validează automat în 4 pași: (1) structură & anti-leak, (2) teste Vitest frontend, (3) contracte DTO & mock-uri, (4) teste automate .NET.*

### 2. Testare Frontend (Vitest & TypeScript)
```bash
cd client
npm test              # Rulare teste unitare & contracte cu Vitest (vitest run)
npm run test:watch    # Mod interactiv watch Vitest în timpul dezvoltării
npm run typecheck     # Verificare statică de tipuri TypeScript (tsc --noEmit)
npm run build         # Verificare compilare bundle de producție
```

### 3. Testare Backend (xUnit)
```bash
dotnet test server/PoliHack.Bmw.sln
```
* **`HealthSmokeTests.cs`:** Verifică disponibilitatea endpoint-ului `/api/health`.
* **`AiEndpointSmokeTests.cs`:** Verifică endpoint-ul `/api/ai/analyze` și comutarea corectă pe Fallback.
* **`ContractSyncTests.cs`:** Asigură sincronizarea 100% a mock-ului Angular cu clasele C#.

---

## 🐙 Cum lucrăm cu GitHub

### Prima dată (o singură persoană creează repo-ul)
1. Pe [github.com](https://github.com) → **New repository** → nume (ex. `polihack-bmw-2026`) → **fără** README → **Create**.
2. În folderul proiectului:
```bash
git init
git add .
git commit -m "Initial commit: starter kit"
git branch -M main
git remote add origin https://github.com/<user>/polihack-bmw-2026.git
git push -u origin main
```
3. **Settings → Collaborators** → adaugă colegii după username.

### Ceilalți colegi (o singură dată)
```bash
git clone https://github.com/<user>/polihack-bmw-2026.git
cd polihack-bmw-2026
```

### Fluxul zilnic (pentru fiecare sarcină)
```bash
git checkout main                             # 1. treci pe main
git pull                                      #    și iei ultima versiune
git checkout -b fe1/pagina-flota              # 2. branch nou: <rol>/<ce-faci>
# ... lucrezi ...
./scripts/hackathon-check.ps1                 # 3. verifici că totul e verde
git add .                                     # 4. pregătești fișierele
git commit -m "Adauga pagina flota"           #    și salvezi local
git push -u origin fe1/pagina-flota           # 5. urci pe GitHub
```
6. Pe GitHub apare butonul **Compare & pull request** → descrii ce ai făcut → **Create pull request**.
7. Așteaptă bifa verde de la **CI** (Actions) și un coleg care dă **Approve** → **Merge** → șterge branch-ul.

### Reguli rapide
* **Nu face push direct pe `main`** – mereu prin Pull Request.
* **Commit-uri mici și dese**, cu mesaje clare („Adauga endpoint stații”, nu „fix”).
* **Fă `git pull` pe `main` des** (la 1–2 ore) ca să eviți conflicte mari.
* **Conflict?** Deschide fișierul în VS Code, alege *Accept Current / Incoming / Both*, apoi `git add .` și `git commit`.
* **Nu urca niciodată chei secrete** (`sk-...`, `.env`) – `.gitignore` și CI-ul te protejează.

---

## 👥 Împărțirea Echipei (2 Backend + 2 Frontend)
* **BE1 – API & Date:** `Program.cs`, `Endpoints/`, `AiContracts.cs`, `shared/datasets/`.
* **BE2 – AI & Calitate:** `OpenAiService.cs` (prompt + fallback), teste xUnit, scripturi, CI.
* **FE1 – Pagini & Integrare:** `features/`, rute, `base-api.service.ts`, `api.models.ts`, mock, teste Vitest.
* **FE2 – Componente & Design:** `shared/components/`, fișierele `.scss`, harta, aspectul demo-ului.

Detalii complete în [docs/GHID_INCEPATORI.md](docs/GHID_INCEPATORI.md); pitch în [docs/HACKATHON_SURVIVAL_GUIDE.md](docs/HACKATHON_SURVIVAL_GUIDE.md).
