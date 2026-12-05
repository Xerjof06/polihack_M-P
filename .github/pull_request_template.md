### 🏡 Descriere Modificare (Ce aduce acest PR?)
<!-- Descrie pe scurt ce ai adaugat sau rezolvat in 1-2 fraze -->

### 🎯 Rol Hackathon & Modul
- [ ] Frontend (Angular 22 + CopilotKit, AG-UI/A2UI, Componente)
- [ ] Backend (.NET 10 Clean Architecture, PostgreSQL, AG-UI SSE)
- [ ] AI Agent (CozyNest Agent Tools, OpenAI / Fallback determinist)
- [ ] Shared (Contracts, Cluj-Napoca Datasets)

### 🛡️ Checklist de Siguranță Hackathon (Bifează înainte de merge!)
- [ ] **Testat local:** Am pornit PostgreSQL, API-ul și aplicația Angular (`dotnet run` / `pnpm start`).
- [ ] **Contract Sync:** Dacă am modificat DTO-urile, am actualizat `shared/contracts/cozynest-contracts.ts`, C# DTOs și `web/src/app/core/models/core.models.ts`.
- [ ] **Fără Secrete:** Nu am comis chei OpenAI (`sk-...`), parole sau fișiere `.env`.
- [ ] **CI Verde:** Toate testele din GitHub Actions (`CozyNest Guardian CI`) au trecut cu succes.
- [ ] **Demo Safe:** Schimbarea nu blochează fluxul de prezentare de 3 minute în fața juriului.
