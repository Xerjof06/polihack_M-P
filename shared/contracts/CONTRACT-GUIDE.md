# Ghidul de Sincronizare în Primele 60 de Minute

Când se anunță tema oficială la PoliHack:

1. **Product Lead + toată echipa (Minutul 0 - 45):**
   Stabiliți scenariul exact pe care îl veți demonstra juriului în 3 minute.
2. **Backend + Frontend + AI (Minutul 45 - 60):**
   Deschideți `server/src/Api/Models/AiContracts.cs` și `client/src/app/core/models/api.models.ts`.
   Modificați câmpurile din `AiAnalysisRequest` și `AiAnalysisResponse` ca să se potrivească cu tema.
3. **Salvați un exemplu de JSON în `client/src/assets/mocks/sample-response.json`:**
   Din acel moment, Frontend-ul lucrează 100% independent pe fișierul mock, iar Backend-ul + AI-ul construiesc logica reală în C#.
