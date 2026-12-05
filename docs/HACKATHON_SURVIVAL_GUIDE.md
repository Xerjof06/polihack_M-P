# 🏆 Ghid Demo & Reziliență — CozyNest

Acest ghid rezumă fluxul de demo de 3 minute și mecanismele de reziliență ale aplicației **CozyNest**.

---

## 🛡️ Reziliență în Demo (Zero 500 la Jurizare)

- **PostgreSQL + Seed automat:** `docker compose up -d` pornește PostgreSQL 16 și aplică automat schema din `scripts/init-postgres.sql`, iar API-ul populează cele 7 cartiere și 28 de proprietăți din Cluj-Napoca la pornire.
- **Fallback determinist AG-UI:** Dacă `OPENAI_API_KEY` lipsește sau are rate-limit, `OpenAiAgentLlmClient` returnează `null`, iar `CozyNestAgentOrchestrator` rulează automat fluxul determinist complet (incluzând evenimente SSE `RUN_STARTED`, `TOOL_CALL_*`, `STATE_SNAPSHOT`, `CUSTOM` A2UI și `TEXT_MESSAGE_*`).
- **Calcule deterministe:** `FairPriceService` și `TrueCostService` calculează exact prețul/mp, delta procentuală, ținta de negociere și costurile de iarnă/renovare în C#, fără aproximări ale LLM-ului.

---

## 🎤 Scenariul de Demo în 3 Minute

1. **0:00 – 0:45 | Căutare după vibe & poză de inspirație:** În panoul din dreapta (`CozyNest Agent`), încarcă o fotografie de interior cozy sau apasă chip-urile rapide (`Doar centrală proprie`, `Liniște vs. Centru`). Lista din stânga elimină automat apartamentele cu mobilier vechi și sortează după `Vibe Match %`.
2. **0:45 – 1:30 | Sincronizare bidirecțională UI ↔ Agent:** Trage sliderul de buget și apasă `✕` pe un apartament capcană (etaj 4 fără lift, încălzire electrică). Starea partajată AG-UI se actualizează instantaneu către agent.
3. **1:30 – 2:15 | Fair-Price, Cost Real & Comparație:** Întreabă *"E preț corect și ce costuri are iarna?"* sau compară 2 favorite. A2UI afișează cardurile deterministe și argumentul de negociere.
4. **2:15 – 3:00 | Programare vizionare cu Human-in-the-Loop (HITL):** Cere programarea unei vizionări. Agentul pregătește formularul HITL editabil cu prețul negociat și mesajul către proprietar; după aprobare (`Aprobă și programează`), cererea este salvată în PostgreSQL (`viewing_requests`).
