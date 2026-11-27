# Ghidul de Sincronizare a Contractelor

Pentru a păstra sincronizarea între Frontend (`web/`) și Backend (`api/`):

1. **Contractul C# (`api/src/Bmw.Application/Diagnostics/`):**
   Actualizați DTO-urile (`AiAnalysisRequestDto.cs`, `AiAnalysisResponseDto.cs`, `AiActionItem.cs`, `McpToolCallItem.cs`, `DealerTicketItem.cs`).
2. **Contractul TypeScript (`web/src/app/core/models/core.models.ts`):**
   Actualizați interfețele echivalente astfel încât proprietățile camelCase să coincidă exact.
3. **Mock-ul JSON (`web/public/mocks/sample-response.json`):**
   Mențineți un payload valid conform contractului pentru modul `LOCAL MOCK (Offline)`.
4. **Verificare automată:**
   Rulați `node scripts/verify-contracts.mjs`, `dotnet test api/Bmw.slnx` și `pnpm -C web test`.
