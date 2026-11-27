import type { CoreModels } from '@Core/models';

export function adaptMockForScenario(
  defaultMock: CoreModels.AiAnalysisResponse,
  request: CoreModels.AiAnalysisRequest,
): CoreModels.AiAnalysisResponse {
  const query =
    `${request.scenarioName} ${request.symptomInput} ${request.vehicleId}`.toLowerCase();

  if (query.includes('alexa') || query.includes('07/26')) {
    return {
      isFallback: true,
      summary:
        "Diagnoză MCP pentru BMW X3 G45 (OS 9 - 07/2026.20): Conform Release Notes 07/2026, integrarea clasică 'Hey Alexa' a fost eliminată pe OS 9 în pregătirea tranziției la Alexa+. În plus, BMW Intelligent Personal Assistant (IPA) nu oferă suport nativ pentru limba română.",
      riskOrEfficiencyLevel: 'WARNING',
      recommendedActions: [
        {
          title: 'Pasul 1: Verificare Release Notes 07/2026.20 (Fără Defect Hardware)',
          description:
            'Nu este necesară programarea în service: eliminarea comenzii vocale clasice Alexa pe OS 9 este o modificare oficială de arhitectură.',
          priority: 'HIGH',
        },
        {
          title: 'Pasul 2: Configurare Limbă pentru BMW Intelligent Personal Assistant',
          description:
            "Setează limba iDrive pe English (UK/US) sau Deutsch în Settings -> Language pentru a utiliza comenzile vocale native 'Hey BMW'.",
          priority: 'MEDIUM',
        },
        {
          title: 'Pasul 3: Alternativă Asistent Vocal în Limba Română',
          description:
            'Folosește Apple CarPlay (Siri) sau Android Auto (Google Assistant) prin butonul de microfon de pe volan (apăsare lungă).',
          priority: 'LOW',
        },
      ],
      mapPoints: defaultMock.mapPoints,
      mcpToolsExecuted: [
        {
          toolName: 'get_vehicle_cardata',
          arguments: '{"vehicleId": "bmw-x3-g45"}',
          resultSummary:
            'BMW X3 G45 (2025) | OS 9 (07/2026.20) | Country: RO | Cotă EU Data Act: 12/50 apeluri (24h)',
        },
        {
          toolName: 'search_release_notes_and_faq',
          arguments:
            '{"symptom": "Comanda vocala Alexa nu mai functioneaza 07/26", "osVersion": "OS 9 (07/2026.20)", "country": "RO"}',
          resultSummary:
            "Match [RN-07/2026.20-OS9]: Eliminarea integrării 'Hey Alexa' pe OS 9 (tranziție Alexa+) și lipsă suport RO în IPA.",
        },
        {
          toolName: 'generate_dealer_ticket',
          arguments:
            '{"vehicleId": "bmw-x3-g45", "diagnosisSummary": "RELEASE_NOTES_07_26_DEPRECATION"}',
          resultSummary:
            'Tichet BMW-CD-2026-0726-ALEXA generat (Vizită service: NU este necesară — comportament documentat în Release Notes).',
        },
      ],
      generatedTicket: {
        ticketId: 'BMW-CD-2026-0726-ALEXA',
        vinModel: 'BMW X3 G45 (2025) — VIN: WBA55GP090N128491',
        rootCauseCategory: 'RELEASE_NOTES_07_26_DEPRECATION',
        technicalPayload:
          '{"osBuild":"OS 9 (07/2026.20)","country":"RO","voiceIntegration":"Alexa Classic Deprecated -> Alexa+ Transition","ipaRomanianSupport":false,"requiresWorkshopVisit":false}',
      },
    };
  }

  if (query.includes('parking') || query.includes('03/2026') || query.includes('i4')) {
    return {
      isFallback: true,
      summary:
        "Diagnoză MCP pentru BMW i4 eDrive40 (OS 8.5 - 03/2026.30): Funcția Remote Parking este blocată din cauza incompatibilității dintre update-ul mașinii 03/2026.30 și versiunea veche a aplicației My BMW (v6.4). Notificarea OTA '11/2025.50' este o alertă fantomă (ghost notification).",
      riskOrEfficiencyLevel: 'WARNING',
      recommendedActions: [
        {
          title: 'Pasul 1: Actualizare Aplicație My BMW la v6.5+',
          description:
            'Descarcă versiunea 6.5 sau mai nouă din App Store / Google Play pentru a restabili protocolul BLE/UWB necesar pentru Remote Control Parking.',
          priority: 'HIGH',
        },
        {
          title: 'Pasul 2: Eliminare Notificare Fantomă OTA 11/2025.50',
          description:
            'Efectuează Sign Out și Sign In în aplicația My BMW pentru a curăța alerta reziduală 11/2025.50 din cache.',
          priority: 'MEDIUM',
        },
        {
          title: 'Pasul 3: Reîmperechere Digital Key & Bluetooth',
          description:
            'Verifică în iDrive -> Doors & Windows -> Digital Key că telefonul are permisiunea de control activă.',
          priority: 'LOW',
        },
      ],
      mapPoints: defaultMock.mapPoints,
      mcpToolsExecuted: [
        {
          toolName: 'get_vehicle_cardata',
          arguments: '{"vehicleId": "bmw-i4-edrive40"}',
          resultSummary:
            'BMW i4 eDrive40 (2025) | OS 8.5 (03/2026.30) | Sync: acum 1h | AppVersion: 6.4 | PendingOtaGhost: 11/2025.50 | Cotă: 8/50',
        },
        {
          toolName: 'search_release_notes_and_faq',
          arguments:
            '{"symptom": "Remote Parking disparut dupa 03/2026.30", "osVersion": "OS 8.5 (03/2026.30)", "country": "DE"}',
          resultSummary:
            'Match [RN-03/2026.30-APP65]: Bug Remote Parking rezolvabil prin update My BMW App la v6.5+ și curățare cache OTA 11/2025.50.',
        },
        {
          toolName: 'generate_dealer_ticket',
          arguments:
            '{"vehicleId": "bmw-i4-edrive40", "diagnosisSummary": "APP_VERSION_MISMATCH_03_26"}',
          resultSummary:
            'Tichet BMW-CD-2026-0326-I4 generat (Rezolvabil prin update aplicație mobilă la v6.5, fără vizită în service).',
        },
      ],
      generatedTicket: {
        ticketId: 'BMW-CD-2026-0326-I4',
        vinModel: 'BMW i4 eDrive40 (2025) — VIN: WBY73AW050FP84920',
        rootCauseCategory: 'APP_VERSION_MISMATCH_03_26',
        technicalPayload:
          '{"carDataSyncAgeHours":1,"osBuild":"OS 8.5 (03/2026.30)","installedAppVersion":"6.4","requiredAppVersion":"6.5+","pendingOtaGhost":"11/2025.50","requiresWorkshopVisit":false}',
      },
    };
  }

  if (query.includes('x5') || query.includes('sua') || query.includes('roaming')) {
    return {
      isFallback: true,
      summary:
        'Diagnoză MCP pentru BMW X5 G05 Import SUA (OS 8.5): Vehiculul are modul telematic TCB/RAM cu eSIM nord-american (AT&T US) fără acord de roaming în Europa/România; serviciile ConnectedDrive și sincronizarea CarData nu sunt active pe infrastructura EU.',
      riskOrEfficiencyLevel: 'CRITICAL',
      recommendedActions: [
        {
          title: 'Pasul 1: Verificare Piață Origine & Modul Telematic (Import US)',
          description:
            'Vehiculele fabricate pentru piața din SUA nu pot fi activate OTA pe serverele europene ConnectedDrive din cauza restricțiilor eSIM.',
          priority: 'HIGH',
        },
        {
          title: 'Pasul 2: Alternativă Conectivitate în Vehicul',
          description:
            'Utilizează Apple CarPlay sau Android Auto pentru navigație, trafic live și asistență vocală în România.',
          priority: 'MEDIUM',
        },
        {
          title: 'Pasul 3: Escaladare Hardware către Service Autorizat BMW',
          description:
            'Pentru evaluare tehnică oficială și verificare compatibilitate retrofit TCB EU, transmite tichetul atașat către dealer.',
          priority: 'LOW',
        },
      ],
      mapPoints: defaultMock.mapPoints,
      mcpToolsExecuted: [
        {
          toolName: 'get_vehicle_cardata',
          arguments: '{"vehicleId": "bmw-x5-g05-us"}',
          resultSummary:
            'BMW X5 G05 Import SUA (2024) | OS 8.5 | Sync: acum 420h | eSIM: AT&T US Telematics | RoamingEU: false',
        },
        {
          toolName: 'check_backend_and_regional_status',
          arguments: '{"country": "RO", "originMarket": "US"}',
          resultSummary:
            'Backend: RESTRICTED_REGIONAL_ESIM | INACTIVE (Modul TCB/RAM US AT&T fara roaming in Europa)',
        },
        {
          toolName: 'generate_dealer_ticket',
          arguments:
            '{"vehicleId": "bmw-x5-g05-us", "diagnosisSummary": "REGIONAL_ESIM_ROAMING_RESTRICTION"}',
          resultSummary:
            'Tichet BMW-CD-2026-US-ROAM generat (Vizită service necesară: DA — evaluare hardware/retrofit).',
        },
      ],
      generatedTicket: {
        ticketId: 'BMW-CD-2026-US-ROAM',
        vinModel: 'BMW X5 G05 Import SUA (2024) — VIN: 5UXCR6C08R9U40112',
        rootCauseCategory: 'REGIONAL_ESIM_ROAMING_RESTRICTION',
        technicalPayload:
          '{"carDataSyncAgeHours":420,"osBuild":"OS 8.5","originMarket":"US","eSimProvider":"AT&T US Telematics","roamingActive":false,"requiresWorkshopVisit":true}',
      },
    };
  }

  return defaultMock;
}
