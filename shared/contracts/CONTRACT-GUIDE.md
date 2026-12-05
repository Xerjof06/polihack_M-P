# Ghidul de Sincronizare a Contractelor — CozyNest

Pentru a păstra sincronizarea între contractele canonice (`shared/`), Backend (`api/`) și Frontend (`web/`):

1. **Contracte canonice (`shared/contracts/cozynest-contracts.ts`):**
   Definește entitățile și DTO-urile de referință: `Neighborhood`, `Property`, `ViewingRequest`, `PropertyFilters`, `FairPriceAnalysis`, `TrueCostBreakdown`, `PropertyComparison`, `A2UiPayload` și `CozyNestSharedState`.
2. **Contracte C# (`api/src/CozyNest.Application/RealEstate/` & `Agent/`):**
   Record-urile C# cu proprietăți camelCase la serializare (`System.Text.Json`) trebuie să coincidă exact cu contractele TypeScript.
3. **Contracte TypeScript (`web/src/app/core/models/core.models.ts`):**
   Interfețele TypeScript utilizate de serviciile Angular și `@copilotkit/angular` trebuie să oglindească exact DTO-urile backend-ului și `CozyNestSharedState`.
4. **Dataset-uri Cluj-Napoca (`shared/datasets/`):**
   - `cluj-neighborhoods.json` (7 cartiere din Cluj-Napoca)
   - `cluj-properties.json` (28 de proprietăți reale/demo pentru `rent` și `buy`, folosite de `CozyNestDbSeeder` pentru PostgreSQL).
5. **Verificare automată:**
   Rulați `node scripts/verify-contracts.mjs`, `dotnet test api/CozyNest.slnx` și `pnpm -C web test`.
