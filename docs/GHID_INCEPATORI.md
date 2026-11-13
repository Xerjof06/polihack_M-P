# 📘 Ghid pentru Începători – Ce face fiecare fișier și cum îl folosim

Acest ghid explică, pe limba celui care abia începe:
- **Ce rol are fiecare fișier din proiect** (într-un format simplu și rapid de urmărit)
- **Care sunt singurele 6 fișiere de modificat** când aflați tema
- **Cum se adaptează proiectul pas cu pas**
- **Cum se împarte munca la 4 oameni** (2 Backend + 2 Frontend)

---

## 1. Imaginea de ansamblu (în 30 de secunde)

Gândește-te la aplicație ca la un **restaurant**:

| Parte | Analogie | Unde e în proiect |
|---|---|---|
| **Frontend (Angular)** | Sala de mese – ce vede și atinge clientul | `client/` |
| **Backend (.NET)** | Bucătăria – unde se prepară datele | `server/` |
| **Contractul (DTO)** | Meniul – ce se poate comanda și cum arată farfuria | `AiContracts.cs` + `api.models.ts` |
| **Mock-ul (JSON fals)** | O farfurie de plastic din vitrină – arată la fel ca mâncarea reală | `sample-response.json` |
| **AI (OpenAI)** | Bucătarul-șef care decide recomandările | `OpenAiService.cs` |
| **Testele** | Inspectorul sanitar care verifică totul înainte de deschidere | `*.spec.ts`, `server/tests/` |

**Fluxul unei cereri:**
1. Utilizatorul apasă butonul **„Rulează Analiza AI”** în browser.
2. Angular trimite o cerere HTTP `POST /api/ai/analyze` către backend.
3. Backend-ul cere AI-ului o analiză (sau întoarce un răspuns de rezervă dacă OpenAI nu răspunde).
4. Backend-ul trimite înapoi un răspuns JSON.
5. Angular afișează JSON-ul pe hartă și în panoul AI.

> 💡 **Regula de aur:** Frontend-ul și Backend-ul trebuie să fie 100% de acord pe **forma JSON-ului**. Cât timp respectă amândouă acest contract, cele două echipe pot lucra complet independent.

---

## 2. ⚡ Cele 6 fișiere esențiale (pe care le modifici la temă nouă)

Când juriul anunță tema, **90% din modificări se fac doar în aceste 6 fișiere**:

| # | Fișier | Ce este | Ce schimbi în el |
|---|---|---|---|
| 1️⃣ | `server/src/Api/Models/AiContracts.cs` | **Contractul C#** | Câmpurile cererii și răspunsului (backend) |
| 2️⃣ | `client/src/app/core/models/api.models.ts` | **Contractul TypeScript** | Exact aceleași câmpuri ca în C# (frontend) |
| 3️⃣ | `client/src/assets/mocks/sample-response.json` | **Răspunsul JSON fals** | Pui date de exemplu conform noii teme |
| 4️⃣ | `server/src/Api/Services/OpenAiService.cs` | **Creierul AI** | Rescrii promptul de sistem și răspunsul de rezervă (fallback) |
| 5️⃣ | `client/src/app/features/dashboard/` | **Pagina principală** | Adaptezi cardurile și textele după tema anunțată |
| 6️⃣ | `client/src/styles.scss` | **Culorile aplicației** | Schimbi variabilele de culoare dacă vreți alt brand |

---

## 3. Ghid fișier cu fișier (Ce face fiecare)

Legendă pentru coloana **„Îl modifici?”**:
- 🔴 **DA** = Trebuie schimbat conform temei
- 🟡 **OPȚIONAL** = Modifici doar dacă adaugi rute, pachete sau servicii noi
- 🟢 **NU** = Configurare gata făcută, nu te atinge de el

---

### 3.1 Rădăcina proiectului & Scripturi

| Fișier | Ce face (pe scurt) | Îl modifici? |
|---|---|---|
| `README.md` | Pagina de start a proiectului: pornire, testare și roluri | 🟡 Doar titlul / descrierea |
| `docker-compose.yml` | Pornește backend-ul într-un container Docker cu o singură comandă | 🟢 NU |
| `.gitignore` | Lista fișierelor care NU se urcă pe GitHub (parole, chei, `node_modules`) | 🟢 NU |
| `.editorconfig` | Asigură că toți membrii echipei folosesc aceeași indentare și spațiere | 🟢 NU |
| `.prettierrc.json` | Reguli de formatare automată pentru codul de frontend | 🟢 NU |
| `.prettierignore` | Fișiere pe care formatarea automată le ignoră | 🟢 NU |
| `.gitattributes` | Previne conflictele de sfârșit de linie între Windows și Mac | 🟢 NU |
| `.vscode/` | Setări comune recomandate pentru VS Code | 🟢 NU |
| `.github/workflows/ci.yml` | Robotul GitHub Actions care rulează automat testele la fiecare push | 🟢 NU |
| `.github/pull_request_template.md` | Checklist care apare când deschizi un Pull Request pe GitHub | 🟢 NU |
| `scripts/hackathon-check.ps1` | Scriptul de verificare completă înainte de push pe **Windows** | 🟢 NU (doar îl rulezi) |
| `scripts/hackathon-check.sh` | Același script de verificare pe **Linux / macOS** | 🟢 NU (doar îl rulezi) |
| `scripts/verify-structure.mjs` | Verifică că folderele există și că nimeni nu a comis chei secrete | 🟢 NU |
| `scripts/verify-contracts.mjs` | Verifică dacă mock-ul JSON se potrivește cu regulile de bază | 🟡 Actualizezi dacă schimbi contractul |

---

### 3.2 Date comune (`shared/`)

| Fișier | Ce face (pe scurt) | Îl modifici? |
|---|---|---|
| `shared/contracts/CONTRACT-GUIDE.md` | Mini-ghid cu pașii pentru prima oră de concurs | 🟢 NU (doar citești) |
| `shared/datasets/bmw-fleet-specs.json` | Date despre mașini electrice BMW (baterie, consum, autonomie) | 🔴 Înlocuiești cu datele temei |
| `shared/datasets/ro-charging-stations.json` | Date GPS despre stațiile de încărcare din România | 🔴 Înlocuiești sau ștergi dacă nu e nevoie |

---

### 3.3 Backend – `server/` (C# / .NET 8)

| Fișier | Ce face (pe scurt) | Îl modifici? |
|---|---|---|
| `PoliHack.Bmw.sln` | Fișierul de soluție .NET (îl deschizi în Visual Studio sau Rider) | 🟢 NU |
| `src/Api/Api.csproj` | Lista pachetelor C# instalate (OpenAI, Swagger etc.) | 🟡 Doar dacă adaugi librării noi |
| `src/Api/Program.cs` | **Punctul de start.** Pornește serverul, CORS, Swagger și rutele | 🟡 Adaugi o linie pentru fiecare rută nouă |
| `src/Api/appsettings.json` | Setări generale ale serverului (nivel de logging) | 🟢 NU |
| `src/Api/appsettings.Development.template.json` | Șablonul din care copiezi fișierul de setări locale | 🟢 NU |
| `src/Api/appsettings.Development.json` | Fișierul tău local unde pui cheia OpenAI (ignorat de Git) | 🟡 Pui cheia ta OpenAI aici |
| `src/Api/Dockerfile` | Instrucțiuni pentru împachetarea API-ului în Docker | 🟢 NU |
| `src/Api/Properties/launchSettings.json` | Spune pe ce port pornește serverul local (5000) | 🟢 NU |
| `src/Api/Models/AiContracts.cs` | **Contractul C#**: definește forma datelor primite și trimise de API | 🔴 DA (primul lucru modificat!) |
| `src/Api/Endpoints/HealthEndpoints.cs` | Ruta `GET /api/health` care răspunde simplu „Healthy” | 🟢 NU |
| `src/Api/Endpoints/AiEndpoints.cs` | Ruta `POST /api/ai/analyze` care apelează AI-ul | 🟡 Copiezi modelul pentru rute noi |
| `src/Api/Services/IAiService.cs` | Interfața C# care promite metoda `AnalyzeScenarioAsync` | 🟢 NU |
| `src/Api/Services/OpenAiService.cs` | Serviciul AI: construiește promptul și răspunsul de rezervă (Fallback) | 🔴 Rescrii promptul și Fallback-ul |
| `tests/Api.Tests/HealthSmokeTests.cs` | Test automat care verifică că `/api/health` răspunde 200 OK | 🟢 NU |
| `tests/Api.Tests/AiEndpointSmokeTests.cs` | Test automat care verifică endpoint-ul de AI (folosind fallback-ul) | 🟡 Ajustezi după noul contract |
| `tests/Api.Tests/ContractSyncTests.cs` | Verifică dacă mock-ul din Angular poate fi citit de clasele C# | 🟡 Ajustezi după noul contract |
| `tests/Api.Tests/Api.Tests.csproj` | Pachetele de test xUnit | 🟢 NU |

---

### 3.4 Frontend – `client/` (Angular 18)

| Fișier | Ce face (pe scurt) | Îl modifici? |
|---|---|---|
| `package.json` | Lista librăriilor npm (Angular, Leaflet, Vitest) și comenzi rapide | 🟡 Doar dacă adaugi pachete noi |
| `package-lock.json` | Versiunile exacte instalate (generat automat de npm) | 🟢 NU (nu edita manual) |
| `angular.json` | Configurarea build-ului Angular și a căilor către stiluri/assets | 🟢 NU |
| `tsconfig.json` / `tsconfig.app.json` | Regulile compilatorului TypeScript | 🟢 NU |
| `vitest.config.ts` | Configurația pentru testele rapide Vitest | 🟢 NU |
| `src/index.html` | Singura pagină HTML unde Angular își desenează interfața | 🟢 NU |
| `src/main.ts` | Punctul de pornire care încarcă aplicația Angular în browser | 🟢 NU |
| `src/styles.scss` | Stiluri globale și variabile de culoare BMW (`--bmw-blue` etc.) | 🟡 Dacă schimbi paleta de culori |
| `src/environments/environment.ts` | Adresa backend-ului (`apiUrl`) și comutatorul `useMocks` | 🟡 Pui `useMocks: false` când backend-ul e gata |
| `src/assets/mocks/sample-response.json` | Răspunsul JSON fals cu care frontend-ul lucrează independent | 🔴 Pui date conform noii teme |
| `src/app/app.config.ts` | Înregistrează router-ul și modulul HTTP la nivel global | 🟢 NU |
| `src/app/app.routes.ts` | Harta paginilor: ce componentă se afișează la fiecare URL | 🟡 Adaugi rute când creezi pagini noi |
| `src/app/app.component.ts/.html/.scss` | Rama aplicației: bara de sus cu titlul și comutatorul Mock/Live | 🟡 Schimbi titlul / sigla |
| `src/app/core/models/api.models.ts` | **Contractul TypeScript**: oglinda exactă a lui `AiContracts.cs` | 🔴 DA (modificat simultan cu C#!) |
| `src/app/core/models/contracts.spec.ts` | Testele Vitest care verifică validitatea datelor din mock | 🟡 Ajustezi după noul contract |
| `src/app/core/services/base-api.service.ts` | Serviciul HTTP care trimite cereri la API și face fallback pe mock | 🟡 Adaugi metode noi de apel |
| `src/app/features/dashboard/*` | Pagina principală (KPIs, slider baterie, hartă, panou AI) | 🔴 Adaptezi după tema concursului |
| `src/app/shared/components/stat-card/*` | Card metric reutilizabil (titlu + valoare mare + badge colorat) | 🟢 NU (îl refolosești în pagini) |
| `src/app/shared/components/map-container/*` | Harta interactivă Leaflet cu markeri și polilinii | 🟡 Doar dacă tema are componentă geografică |
| `src/app/shared/components/ai-drawer/*` | Panoul lateral care afișează rezumatul și acțiunile recomandate | 🟡 Adaptezi etichetele după temă |

> 💡 **Cum funcționează o componentă Angular:** fiecare componentă are 3 fișiere dedicate:
> - `.ts` = **Logica** (variabile, calcule, ce se întâmplă la click)
> - `.html` = **Structura** (butoane, texte, ce apare pe ecran)
> - `.scss` = **Aspectul** (culori, dimensiuni, spațieri)

---

## 4. Cum integrăm scheletul într-un proiect nou (pas cu pas)

Când se anunță tema oficială la PoliHack:

```mermaid
flowchart LR
    A["1. Scenariu Demo (30 min)"] --> B["2. Înghețare Contract (15 min)"]
    B --> C["3. Actualizare Mock JSON"]
    C --> D["4. Verificare cu Script"]
    D --> E["5. Dezvoltare în Paralel"]
    E --> F["6. Integrare Live Finală"]
```

### Pasul 1 – Scenariul (Toată echipa, 30 min)
Stabiliți povestea de 3 minute pentru juriu:
- Ce problemă rezolvați?
- Ce introduce utilizatorul?
- Ce calculează și recomandă AI-ul?

### Pasul 2 – Contractul DTO (BE1 + FE1 împreună, 15 min)
Modificați simultan câmpurile în cele două fișiere de contract:
- În **C#**: `server/src/Api/Models/AiContracts.cs`
- În **TypeScript**: `client/src/app/core/models/api.models.ts`

### Pasul 3 – Mock-ul JSON (FE1, 10 min)
Completați `client/src/assets/mocks/sample-response.json` cu date realiste conform noului contract.

### Pasul 4 – Verificare automată (Oricine, 1 min)
Rulați scriptul de verificare:
```bash
./scripts/hackathon-check.ps1
```
Dacă apar erori, actualizați testele (`contracts.spec.ts`, `ContractSyncTests.cs`, `verify-contracts.mjs`) ca să reflecte noile câmpuri.

### Pasul 5 – Dezvoltare în paralel (Toată echipa)
- **Frontend-ul** lucrează 100% pe baza fișierului mock (nu are nevoie de backend).
- **Backend-ul** scrie logica de calcul și promptul AI (nu depinde de frontend).

### Pasul 6 – Conectarea finală (La sfârșit)
Când backend-ul este gata, comutați modul de date din bara de sus pe `LIVE C# BACKEND` (sau schimbați `useMocks: false` în `environment.ts`). Dacă ambele părți au respectat contractul stabilit la Pasul 2, integrarea funcționează din prima secundă.

---

## 5. Împărțirea pe 4 oameni (2 Backend + 2 Frontend)

```mermaid
flowchart TD
    subgraph BE ["Echipa Backend"]
        B1["👨‍💻 BE1: API & Date"]
        B2["🤖 BE2: AI & Calitate"]
    end
    subgraph FE ["Echipa Frontend"]
        F1["🧭 FE1: Pagini & Integrare"]
        F2["🎨 FE2: Componente & Design"]
    end
    B1 <-->|"Contract comun DTO"| F1
    B2 -->|"Prompt + Fallback"| B1
    F2 -->|"Componente UI"| F1
```

### 👨‍💻 BE1 – Backend: API & Date
- **Răspunde de:** `Program.cs`, `Endpoints/`, `AiContracts.cs`, `shared/datasets/`
- Creează endpoint-uri noi în Minimal API (ex. `GET /api/vehicles`, `GET /api/stations`).
- Încarcă și prelucrează datele (calcule de consum, rute, distanțe).
- Testează rutele direct în Swagger UI (`http://localhost:5000/swagger`).

### 🤖 BE2 – Backend: AI & Calitate
- **Răspunde de:** `OpenAiService.cs`, `IAiService.cs`, `server/tests/`, `scripts/`
- Scrie `systemPrompt`-ul pentru OpenAI și se asigură că LLM-ul răspunde în formatul JSON cerut.
- Pregătește metoda `BuildFallbackResponse` cu date impecabile (asta salvează demo-ul dacă pică netul!).
- Menține testele xUnit verzi și verifică CI-ul pe GitHub.

### 🧭 FE1 – Frontend: Pagini & Integrare
- **Răspunde de:** `features/`, `app.routes.ts`, `base-api.service.ts`, `api.models.ts`, mock JSON
- Creează paginile aplicației și le conectează la rute.
- Adaugă metode în `BaseApiService` pentru a chema rutele construite de BE1.
- Menține testele Vitest (`npm test`) și face comutarea finală Mock → Live.

### 🎨 FE2 – Frontend: Componente & Design
- **Răspunde de:** `shared/components/`, `styles.scss`, toate fișierele `.scss`
- Construiește componente vizuale noi (grafice, carduri, tabele, pop-up-uri).
- Personalizează harta Leaflet (culori, iconițe, pop-up-uri).
- Se asigură că interfața arată impecabil pe proiector: responsive, fără erori vizuale, tematică Dark Cockpit.

---

## 6. Reguli de lucru în echipă (Anti-Conflicte Git)

1. **Nimeni nu face commit direct pe `main`.** Fiecare lucrează pe branch-ul propriu (`be1/nume-task`, `fe2/design-harta`).
2. **Nu editați același fișier simultan.** Respectați fișierele fiecărui rol din secțiunea 5.
3. **Contractul se modifică doar de comun acord** între BE1 și FE1.
4. **Înainte de fiecare `git push`, rulați:**
   ```bash
   ./scripts/hackathon-check.ps1
   ```
   Dacă e verde, puteți face push în siguranță.
5. **Faceți `git pull` des** de pe `main` (la fiecare 1–2 ore) ca să nu acumulați diferențe mari de cod.
6. **Cu 2 ore înainte de jurizare:** opriți adăugarea de funcționalități noi. Repetați doar demo-ul și asigurați-vă că fallback-ul funcționează chiar și cu netul oprit!

---

## 7. Glosar rapid de termeni

| Termen | Ce înseamnă pe scurt |
|---|---|
| **API** | O listă de adrese web (URL-uri) prin care frontend-ul cere sau trimite date la backend. |
| **Endpoint** | O adresă specifică din API (ex: `POST /api/ai/analyze`). |
| **DTO / Contract** | Forma exactă a obiectului JSON schimbat între frontend și backend (aceleași proprietăți în C# și TypeScript). |
| **Mock** | Date simulate (false) salvate într-un JSON local, folosite cât timp backend-ul încă se construiește. |
| **Fallback** | Răspuns de rezervă gata pregătit în C#, returnat instantaneu dacă OpenAI are erori sau nu există internet. |
| **CORS** | O permisiune de securitate din browser care lasă Angular (portul 4200) să vorbească cu serverul .NET (portul 5000). |
| **Componentă** | O piesă vizuală modulară de interfață, formată din 3 fișiere (`.ts` logică, `.html` structură, `.scss` stil). |
| **Service** | O clasă dedicată care se ocupă de o singură treabă (ex: apelurile HTTP către backend). |
| **Signal** | Mecanism modern din Angular: când o variabilă se schimbă, ecranul se actualizează automat fără refresh. |
| **Swagger UI** | O pagină web (`/swagger`) unde poți apăsa butoane și trimite cereri de test direct către API, fără frontend. |
| **CI (Continuous Integration)** | Un robot pe GitHub care rulează automat testele la fiecare Pull Request și vă avertizează dacă s-a stricat ceva. |
