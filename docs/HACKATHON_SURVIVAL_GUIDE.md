# 🏆 Hackathon Survival & Winning Guide (PoliHack x BMW TechWorks)

Un ghid condensat pentru echipă ca să maximizați punctajul juriului și să evitați capcanele clasice ale hackathoanelor.

---

## ⏱️ Regula Primelor 60 de Minute (Anti-Blocaj)

1. **Minutul 0 – 30:** Stabiliți **povestea demonstrabilă în 3 minute** (user persona, scenariul BMW specific, problema rezolvată).
2. **Minutul 30 – 60:** Înghețați contractele DTO:
   - Modificați `server/src/Api/Models/AiContracts.cs` și `client/src/app/core/models/api.models.ts`.
   - Actualizați `client/src/assets/mocks/sample-response.json`.
   - Rulați `node scripts/verify-contracts.mjs` – dacă trece, **Frontend-ul lucrează 100% pe mock-uri**, iar Backend-ul pe logica reală fără să se blocheze reciproc!

---

## 🛡️ Strategia de Reziliență în Demo (Fără 500 la Jurizare)

* **Problema:** La jurizare, rețeaua Wi-Fi a hackathonului se blochează, sau OpenAI are rate-limit (429) ori timeout.
* **Soluția deja implementată:** În `OpenAiService.cs`, orice eroare sau lipsă a cheii comută automat și instantaneu pe **Fallback Response determinist**.
* **Frontend Toggle:** Angular are flag-ul `useMocks: true/false` în bara de sus. Dacă backend-ul pică sau nu există internet, comutați instantaneu pe Mock fără ca juriul să observe vreo eroare!

---

## 🎤 Structura Câștigătoare a Pitch-ului de 3 Minute

| Interval | Secțiune | Ce spui / Ce arăți |
|---|---|---|
| **0:00 – 0:30** | **Cârligul & Problema** | Statistică clară: *"48% dintre șoferii de BMW EV încă suferă de range anxiety..."* |
| **0:30 – 2:00** | **Live Demo (Inima Prezentării)** | Arătați interfața live: vehiculul conectat, scenariul simulat, AI-ul calculând ruta optimă și stațiile pe hartă. |
| **2:00 – 2:30** | **Arhitectura Tehnică** | *"Backend scalabil în .NET 8 Minimal API, Frontend Angular 18 Standalone, Leaflet GIS și LLM Orchestration cu fallback fail-safe."* |
| **2:30 – 3:00** | **Impact de Business & Încheiere** | Economie de timp, costuri reduse per flotă, apel la acțiune memorabil. |

---

## 🛠️ Comenzi Rapide pentru Toată Echipa

```bash
# Verificare locală completă înainte de Push (Rulează ambele teste):
./scripts/hackathon-check.ps1      # Pe Windows (PowerShell)
./scripts/hackathon-check.sh       # Pe Linux / macOS

# Rulare teste C# manual:
dotnet test server/PoliHack.Bmw.sln

# Verificare rapidă contracte:
node scripts/verify-contracts.mjs
```
