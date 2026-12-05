import { Injectable, computed, signal } from '@angular/core';
import type { CoreModels } from '@Core/models';

export interface AssistantChatEntry {
  readonly id: string;
  readonly role: 'user' | 'assistant';
  readonly text: string;
  readonly imagePreviewUrl?: string;
  readonly a2uiCards?: readonly CoreModels.A2UiPayload[];
}

export interface WorkspaceNotice {
  readonly kind: 'info' | 'success' | 'warning' | 'danger';
  readonly text: string;
}

const DEFAULT_QUICK_CHIPS: readonly CoreModels.QuickChip[] = [
  {
    id: 'chip-central',
    label: 'Doar centrală proprie',
    prompt: 'Filtrează doar apartamente cu centrală proprie',
    icon: 'flame',
  },
  {
    id: 'chip-quiet',
    label: 'Liniște vs. Centru',
    prompt: 'Caută apartament cozy liniștit în Grigorescu sau Gheorgheni',
    icon: 'sparkles',
  },
  {
    id: 'chip-wfh',
    label: 'Birou Work-from-Home',
    prompt: 'Vreau apartament pregătit pentru work-from-home',
    icon: 'laptop',
  },
  {
    id: 'chip-pet',
    label: 'Pet-friendly',
    prompt: 'Arată doar opțiuni pet-friendly',
    icon: 'heart',
  },
];

const INITIAL_ASSISTANT_MESSAGE: AssistantChatEntry = {
  id: 'welcome-msg',
  role: 'assistant',
  text: 'Bună! Sunt CozyNest Agent pentru Cluj-Napoca. Spune-mi ce atmosferă cauți (sau încarcă o poză de inspirație) și îți găsesc apartamente cozy, cu preț corect și fără capcane ascunse.',
};

@Injectable()
export class CnWorkspaceStateService {
  public readonly mode = signal<CoreModels.ListingFilterMode>('all');
  public readonly filters = signal<CoreModels.PropertyFilters>({
    mode: 'all',
    maxPrice: null,
    minSqm: null,
    rooms: null,
    neighborhoodId: null,
    vibeTags: [],
    petFriendly: false,
    centralHeatingOnly: false,
    workFromHomeReady: false,
    excludeIds: [],
    searchQuery: null,
  });

  public readonly listings = signal<readonly CoreModels.Property[]>([]);
  public readonly neighborhoods = signal<readonly CoreModels.Neighborhood[]>([]);
  public readonly favoriteIds = signal<readonly string[]>([]);
  public readonly rejectedIds = signal<readonly string[]>([]);
  public readonly selectedPropertyId = signal<string | null>(null);
  public readonly comparisonIds = signal<readonly string[]>([]);
  public readonly activeView = signal<CoreModels.ActiveWorkspaceView>('grid');
  public readonly scheduledViewings = signal<readonly CoreModels.ViewingRequest[]>([]);
  public readonly quickChips = signal<readonly CoreModels.QuickChip[]>(DEFAULT_QUICK_CHIPS);
  public readonly activeAnalysis = signal<CoreModels.PropertyAnalysis | null>(null);
  public readonly activeComparison = signal<CoreModels.PropertyComparison | null>(null);
  public readonly highlightedRedFlagPropertyId = signal<string | null>(null);
  public readonly pendingViewingDraft = signal<CoreModels.ViewingBookingDraft | null>(null);

  public readonly assistantOpen = signal<boolean>(true);
  public readonly favoritesOnly = signal<boolean>(false);
  public readonly loadingListings = signal<boolean>(false);
  public readonly activeStep = signal<string | null>(null);
  public readonly notice = signal<WorkspaceNotice | null>(null);
  public readonly chatEntries = signal<readonly AssistantChatEntry[]>([INITIAL_ASSISTANT_MESSAGE]);

  public readonly visibleListings = computed(() => {
    const rejected = new Set(this.rejectedIds());
    const favorites = new Set(this.favoriteIds());
    const onlyFavs = this.favoritesOnly();

    return this.listings().filter(item => {
      if (rejected.has(item.id)) {
        return false;
      }

      if (onlyFavs && !favorites.has(item.id)) {
        return false;
      }

      return true;
    });
  });

  public readonly sharedStateSnapshot = computed<CoreModels.CozyNestSharedState>(() => ({
    mode: this.mode(),
    filters: this.filters(),
    listings: this.listings(),
    favoriteIds: this.favoriteIds(),
    rejectedIds: this.rejectedIds(),
    selectedPropertyId: this.selectedPropertyId(),
    comparisonIds: this.comparisonIds(),
    activeView: this.activeView(),
    scheduledViewings: this.scheduledViewings(),
    quickChips: this.quickChips(),
    activeAnalysis: this.activeAnalysis(),
    activeComparison: this.activeComparison(),
    highlightedRedFlagPropertyId: this.highlightedRedFlagPropertyId(),
    pendingViewingDraft: this.pendingViewingDraft(),
  }));

  public applySnapshotFromAgent(snapshot: Partial<CoreModels.CozyNestSharedState>): void {
    if (snapshot.mode !== undefined) {
      this.mode.set(snapshot.mode);
    }

    if (snapshot.filters !== undefined) {
      this.filters.set(snapshot.filters);
    }

    if (snapshot.listings !== undefined) {
      this.listings.set(snapshot.listings);
    }

    if (snapshot.favoriteIds !== undefined) {
      this.favoriteIds.set(snapshot.favoriteIds);
    }

    if (snapshot.rejectedIds !== undefined) {
      this.rejectedIds.set(snapshot.rejectedIds);
    }

    if (snapshot.selectedPropertyId !== undefined) {
      this.selectedPropertyId.set(snapshot.selectedPropertyId);
    }

    if (snapshot.comparisonIds !== undefined) {
      this.comparisonIds.set(snapshot.comparisonIds);
    }

    if (snapshot.activeView !== undefined) {
      this.activeView.set(snapshot.activeView);
    }

    if (snapshot.scheduledViewings !== undefined) {
      this.scheduledViewings.set(snapshot.scheduledViewings);
    }

    if (snapshot.quickChips !== undefined && snapshot.quickChips.length > 0) {
      this.quickChips.set(snapshot.quickChips);
    }

    if (snapshot.activeAnalysis !== undefined) {
      this.activeAnalysis.set(snapshot.activeAnalysis);
    }

    if (snapshot.activeComparison !== undefined) {
      this.activeComparison.set(snapshot.activeComparison);
    }

    if (snapshot.highlightedRedFlagPropertyId !== undefined) {
      this.highlightedRedFlagPropertyId.set(snapshot.highlightedRedFlagPropertyId);
    }

    if (snapshot.pendingViewingDraft !== undefined) {
      this.pendingViewingDraft.set(snapshot.pendingViewingDraft);
    }
  }

  public addUserChatEntry(text: string, imagePreviewUrl?: string): void {
    this.chatEntries.update(entries => [
      ...entries,
      {
        id: `user-${Date.now()}-${entries.length}`,
        role: 'user',
        text,
        imagePreviewUrl,
      },
    ]);
  }

  public addAssistantChatEntry(
    text: string,
    a2uiCards: readonly CoreModels.A2UiPayload[] = [],
  ): void {
    this.chatEntries.update(entries => [
      ...entries,
      {
        id: `assistant-${Date.now()}-${entries.length}`,
        role: 'assistant',
        text,
        a2uiCards,
      },
    ]);
  }

  public resetChat(): void {
    this.chatEntries.set([INITIAL_ASSISTANT_MESSAGE]);
    this.pendingViewingDraft.set(null);
  }
}
