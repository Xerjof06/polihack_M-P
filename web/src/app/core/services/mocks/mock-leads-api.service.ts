import { Injectable, signal } from '@angular/core';
import { Observable } from 'rxjs';
import type { CoreModels } from '@Core/models';
import { CnBaseMockApiService } from '@Core/services/mocks/base-mock-api.service';
import neighborhoodsDataset from '@Datasets/cluj-neighborhoods.json';
import propertiesDataset from '@Datasets/cluj-properties.json';

interface RawPropertySeed {
  readonly id: string;
  readonly title: string;
  readonly mode: CoreModels.ListingMode;
  readonly price: number;
  readonly rooms: number;
  readonly neighborhoodId: string;
  readonly heatingType: CoreModels.HeatingType;
  readonly petFriendly: boolean;
  readonly workFromHomeReady: boolean;
  readonly redFlags: readonly string[];
}

interface RawNeighborhoodSeed {
  readonly id: string;
  readonly name: string;
}

const PROPERTY_MAP = new Map<string, RawPropertySeed>(
  (propertiesDataset as readonly RawPropertySeed[]).map(item => [item.id, item]),
);

const NEIGHBORHOOD_MAP = new Map<string, string>(
  (neighborhoodsDataset as readonly RawNeighborhoodSeed[]).map(item => [item.id, item.name]),
);

function buildSeededLeads(): readonly CoreModels.PreQualifiedLead[] {
  const now = Date.now();
  const prop1 = PROPERTY_MAP.get('prop-cj-01');
  const prop6 = PROPERTY_MAP.get('prop-cj-06');
  const prop17 = PROPERTY_MAP.get('prop-cj-17');

  return [
    {
      id: 'lead-demo-01',
      propertyId: prop1?.id ?? 'prop-cj-01',
      propertyTitle: prop1?.title ?? 'Apartament scandinav luminos lângă Iulius Parc',
      propertyNeighborhood:
        NEIGHBORHOOD_MAP.get(prop1?.neighborhoodId ?? 'gheorgheni') ?? 'Gheorgheni',
      propertyMode: prop1?.mode ?? 'rent',
      propertyPrice: prop1?.price ?? 620,
      clientName: 'Alex Popescu',
      clientPhone: '+40 745 218 490',
      clientEmail: 'alex.popescu@example.com',
      preferredMoveIn: 'Din ianuarie',
      clientNote: 'Pot veni la vizionare după ora 17:30 în timpul săptămânii.',
      budgetMaxEur: 650,
      desiredRooms: 2,
      keyPreferences: ['Pet-friendly', 'Aproape de parc', 'Birou WFH', 'Centrală proprie'],
      readinessLabel: 'Gata de vizionare',
      matchScore: 92,
      aiSummary:
        'Alex caută un apartament de 2 camere de închiriat în Gheorgheni cu buget de 650 €, aproape de Iulius Parc și cu mutare din ianuarie. Are un cățel de talie mică, lucrează remote și apreciază lumina naturală și centrala proprie.',
      chatTranscript: [
        {
          role: 'user',
          content:
            'Caut un apartament de 2 camere de închiriat în Gheorgheni, maxim 650 €, să accepte animale de companie.',
          timestamp: new Date(now - 192 * 60_000).toISOString(),
        },
        {
          role: 'assistant',
          content:
            'Am găsit opțiuni luminoase în Gheorgheni, lângă Iulius Parc, toate cu centrală proprie și pet-friendly.',
          timestamp: new Date(now - 191 * 60_000).toISOString(),
        },
        {
          role: 'user',
          content:
            'Lucrez de acasă și vreau să mă mut din ianuarie. Apartamentul de pe Vaida Voevod arată foarte bine.',
          timestamp: new Date(now - 189 * 60_000).toISOString(),
        },
        {
          role: 'assistant',
          content:
            'Este la 620 €, are birou separat, balcon deschis și geam la baie — se încadrează excelent în bugetul tău.',
          timestamp: new Date(now - 188 * 60_000).toISOString(),
        },
      ],
      status: 'new',
      createdAtUtc: new Date(now - 120 * 60_000).toISOString(),
    },
    {
      id: 'lead-demo-02',
      propertyId: prop6?.id ?? 'prop-cj-06',
      propertyTitle: prop6?.title ?? 'Apartament 2 camere renovat lângă Parcul Rozelor',
      propertyNeighborhood:
        NEIGHBORHOOD_MAP.get(prop6?.neighborhoodId ?? 'grigorescu') ?? 'Grigorescu',
      propertyMode: prop6?.mode ?? 'rent',
      propertyPrice: prop6?.price ?? 650,
      clientName: 'Ioana Mureșan',
      clientPhone: '+40 723 894 112',
      clientEmail: 'ioana.muresan@example.com',
      preferredMoveIn: 'Luna viitoare',
      clientNote: 'Interesată de contract pe minim 12 luni.',
      budgetMaxEur: 700,
      desiredRooms: 2,
      keyPreferences: ['Zonă liniștită', 'Aproape de parc', 'Centrală proprie', 'Mobilat modern'],
      readinessLabel: 'Gata de vizionare',
      matchScore: 88,
      aiSummary:
        'Ioana dorește un apartament liniștit de 2 camere în Grigorescu, în buget de 700 €, pentru mutare luna viitoare. Preferă finisaje calde, aproape de Parcul Rozelor și contract pe termen lung.',
      chatTranscript: [
        {
          role: 'user',
          content: 'Vreau o chirie liniștită cu 2 camere în Grigorescu, buget până în 700 €.',
          timestamp: new Date(now - 375 * 60_000).toISOString(),
        },
        {
          role: 'assistant',
          content:
            'Îți recomand apartamentul renovat de lângă Parcul Rozelor, la 650 € cu orientare spre curte interioară.',
          timestamp: new Date(now - 374 * 60_000).toISOString(),
        },
        {
          role: 'user',
          content: 'Are centrală proprie și costuri mici iarna?',
          timestamp: new Date(now - 370 * 60_000).toISOString(),
        },
        {
          role: 'assistant',
          content:
            'Da, are centrală proprie și izolație termică, cu utilități de iarnă estimate sub media zonei.',
          timestamp: new Date(now - 369 * 60_000).toISOString(),
        },
      ],
      status: 'new',
      createdAtUtc: new Date(now - 300 * 60_000).toISOString(),
    },
    {
      id: 'lead-demo-03',
      propertyId: prop17?.id ?? 'prop-cj-17',
      propertyTitle: prop17?.title ?? 'Apartament 2 camere scandinav, Iulius Parc',
      propertyNeighborhood:
        NEIGHBORHOOD_MAP.get(prop17?.neighborhoodId ?? 'gheorgheni') ?? 'Gheorgheni',
      propertyMode: prop17?.mode ?? 'buy',
      propertyPrice: prop17?.price ?? 172000,
      clientName: 'Andrei Ionescu',
      clientPhone: '+40 751 402 778',
      clientEmail: null,
      preferredMoveIn: 'Imediat (credit pre-aprobat)',
      clientNote: 'Avem pre-aprobare bancară, putem semna rapid dacă actele sunt în regulă.',
      budgetMaxEur: 180000,
      desiredRooms: 2,
      keyPreferences: ['Credit pre-aprobat', 'Bloc nou', 'Cu lift', 'Centrală proprie'],
      readinessLabel: 'Gata de vizionare',
      matchScore: 94,
      aiSummary:
        'Andrei caută un apartament de 2 camere de cumpărat lângă Iulius Parc până în 180.000 €, cu credit bancar deja pre-aprobat. Prioritatea lui este un bloc nou cu lift, fără semnale de risc în acte.',
      chatTranscript: [
        {
          role: 'user',
          content: 'Caut să cumpăr 2 camere în Gheorgheni până în 180.000 €, bloc cu lift.',
          timestamp: new Date(now - 1460 * 60_000).toISOString(),
        },
        {
          role: 'assistant',
          content:
            'Apartamentul scandinav de lângă Iulius Parc (172.000 €, 54 mp) are lift și zero semnale de risc.',
          timestamp: new Date(now - 1459 * 60_000).toISOString(),
        },
        {
          role: 'user',
          content: 'Prețul pe mp este corect față de zona Gheorgheni?',
          timestamp: new Date(now - 1455 * 60_000).toISOString(),
        },
        {
          role: 'assistant',
          content:
            'Da, 3.185 €/mp este ușor sub mediana cartierului pentru construcții recente lângă parc.',
          timestamp: new Date(now - 1454 * 60_000).toISOString(),
        },
      ],
      status: 'contacted',
      createdAtUtc: new Date(now - 1440 * 60_000).toISOString(),
    },
  ];
}

@Injectable({ providedIn: 'root' })
export class CnMockLeadsApiService extends CnBaseMockApiService {
  private readonly _leads = signal<readonly CoreModels.PreQualifiedLead[]>(buildSeededLeads());

  public getLeads(
    status?: CoreModels.LeadStatus | 'all',
  ): Observable<readonly CoreModels.PreQualifiedLead[]> {
    const items = this._leads();
    const filtered =
      status === undefined || status === 'all' ? items : items.filter(l => l.status === status);

    return this.respond(filtered);
  }

  public createLead(
    request: CoreModels.CreateLeadRequest,
  ): Observable<CoreModels.PreQualifiedLead> {
    if (!request.consentToShareChat) {
      return this.failWithProblem('consent-required');
    }

    const phone = request.clientPhone?.trim() ?? '';
    const email = request.clientEmail?.trim() ?? '';

    if (phone.length === 0 && email.length === 0) {
      return this.failWithProblem('contact-required');
    }

    const property = PROPERTY_MAP.get(request.propertyId);

    if (property === undefined) {
      return this.failWithProblem('property-not-found');
    }

    const neighborhoodName = NEIGHBORHOOD_MAP.get(property.neighborhoodId) ?? 'Cluj-Napoca';
    const userText = request.chatTranscript
      .filter(m => m.role === 'user')
      .map(m => m.content)
      .join(' ')
      .toLowerCase();

    const preferences: string[] = [];

    if (
      request.activeFilters?.petFriendly === true ||
      userText.includes('pet') ||
      userText.includes('animal')
    ) {
      preferences.push('Pet-friendly');
    }

    if (
      request.activeFilters?.centralHeatingOnly === true ||
      userText.includes('central') ||
      property.heatingType === 'central_own'
    ) {
      preferences.push('Centrală proprie');
    }

    if (
      request.activeFilters?.workFromHomeReady === true ||
      userText.includes('birou') ||
      userText.includes('wfh')
    ) {
      preferences.push('Birou WFH');
    }

    if (userText.includes('parc')) {
      preferences.push('Aproape de parc');
    }

    if (preferences.length === 0 && property.petFriendly) {
      preferences.push('Pet-friendly');
    }

    const budgetMax = request.activeFilters?.maxPrice ?? property.price;
    const desiredRooms = request.activeFilters?.rooms ?? property.rooms;
    const firstName = request.clientName.trim().split(/\s+/)[0] ?? 'Clientul';
    const modeLabel = property.mode === 'rent' ? 'închiriere' : 'cumpărare';
    const moveInText = request.preferredMoveIn?.trim() || null;

    const matchScore = Math.min(
      98,
      Math.max(
        58,
        82 +
          (property.price <= budgetMax ? 8 : -6) +
          (property.rooms === desiredRooms ? 5 : -4) -
          (property.redFlags.length > 0 ? 6 : 0),
      ),
    );

    const created: CoreModels.PreQualifiedLead = {
      id: `lead-${Date.now()}`,
      propertyId: property.id,
      propertyTitle: property.title,
      propertyNeighborhood: neighborhoodName,
      propertyMode: property.mode,
      propertyPrice: property.price,
      clientName: request.clientName.trim(),
      clientPhone: phone.length > 0 ? phone : null,
      clientEmail: email.length > 0 ? email : null,
      preferredMoveIn: moveInText,
      clientNote: request.clientNote?.trim() || null,
      budgetMaxEur: budgetMax,
      desiredRooms,
      keyPreferences: preferences.slice(0, 6),
      readinessLabel: phone.length > 0 ? 'Gata de vizionare' : 'Interes activ',
      matchScore,
      aiSummary: `${firstName} este interesat(ă) de o locuință de ${modeLabel} cu ${desiredRooms} camere în ${neighborhoodName} (buget ~${budgetMax} €). Solicită vizionare pentru „${property.title}” pe baza conversației cu asistentul (${request.chatTranscript.length} mesaje).`,
      chatTranscript: request.chatTranscript.slice(-25),
      status: 'new',
      createdAtUtc: new Date().toISOString(),
    };

    this._leads.update(current => [created, ...current]);

    return this.respond(created);
  }

  public updateLeadStatus(
    id: string,
    status: CoreModels.LeadStatus,
  ): Observable<CoreModels.PreQualifiedLead> {
    const existing = this._leads().find(item => item.id === id);

    if (existing === undefined) {
      return this.failWithProblem('lead-not-found');
    }

    const updated: CoreModels.PreQualifiedLead = { ...existing, status };
    this._leads.update(items => items.map(item => (item.id === id ? updated : item)));

    return this.respond(updated);
  }
}
