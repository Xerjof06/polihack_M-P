import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  CopilotKit,
  connectAgentContext,
  injectAgentStore,
  registerFrontendTool,
} from '@copilotkit/angular';
import { Observable, Subject, of } from 'rxjs';
import { catchError, finalize, switchMap, tap } from 'rxjs/operators';
import { z } from 'zod';
import {
  CnAssistantDockView,
  InspirationPhotoUpload,
} from '@App/features/explore/pages/explore/views/assistant-dock/assistant-dock.view';
import { CnFilterBarView } from '@App/features/explore/pages/explore/views/filter-bar/filter-bar.view';
import {
  CnLeadRequestModalView,
  LeadSubmissionPayload,
} from '@App/features/explore/pages/explore/views/lead-request-modal/lead-request-modal.view';
import { CnPropertyCompareView } from '@App/features/explore/pages/explore/views/property-compare/property-compare.view';
import { CnPropertyDetailView } from '@App/features/explore/pages/explore/views/property-detail/property-detail.view';
import { CnPropertyGridView } from '@App/features/explore/pages/explore/views/property-grid/property-grid.view';
import { CnWorkspaceStateService } from '@App/features/explore/services/workspace-state.service';
import type { CoreModels } from '@Core/models';
import { CnErrorHandlerService } from '@Core/services/error-handler.service';
import { CnLeadsApiService } from '@Core/services/leads-api.service';
import { CnLoadingService } from '@Core/services/loading.service';
import { CnPropertiesApiService } from '@Core/services/properties-api.service';
import { CnNoticeComponent } from '@Ui/index';

@Component({
  selector: 'cn-explore-page',
  providers: [CnWorkspaceStateService],
  imports: [
    CnNoticeComponent,
    CnFilterBarView,
    CnLeadRequestModalView,
    CnPropertyGridView,
    CnPropertyDetailView,
    CnPropertyCompareView,
    CnAssistantDockView,
  ],
  templateUrl: './explore.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnWorkspace',
    '[class.cnWorkspace--collapsed]': '!state.assistantOpen()',
  },
})
export class CnExplorePage implements OnInit {
  private readonly _copilotKit = inject(CopilotKit);
  private readonly _agentStore = injectAgentStore('default');
  private readonly _propertiesApi = inject(CnPropertiesApiService);
  private readonly _leadsApi = inject(CnLeadsApiService);
  private readonly _loading = inject(CnLoadingService);
  private readonly _errorHandler = inject(CnErrorHandlerService);
  private readonly _destroyRef = inject(DestroyRef);

  private readonly _searchTrigger$ = new Subject<CoreModels.PropertyFilters>();
  private readonly _pendingA2UiCards = signal<CoreModels.A2UiPayload[]>([]);
  private readonly _agentBusy = signal<boolean>(false);
  private _activeSearchId = 0;
  private _currentRunFailed = false;
  private _lastHandledAssistantMessageId: string | null = null;

  protected readonly state = inject(CnWorkspaceStateService);
  protected readonly leadModalProperty = signal<CoreModels.Property | null>(null);
  protected readonly submittingLead = signal<boolean>(false);
  protected readonly leadSubmitError = signal<string | null>(null);
  protected readonly sharedChatMessageCount = computed(
    () => this.state.chatEntries().filter(entry => entry.id !== 'welcome-msg').length,
  );
  protected readonly isAgentRunning = computed(
    () => this._agentBusy() || this._agentStore().isRunning(),
  );

  public constructor() {
    this.registerCopilotTools();
    this.bindAgentContextAndSync();
    this.bindAgentEvents();
    this.listenToPropertySearches();
  }

  public ngOnInit(): void {
    this._propertiesApi
      .getNeighborhoods()
      .pipe(
        catchError((error: unknown) => {
          this.state.notice.set({ kind: 'danger', text: this._errorHandler.handleError(error) });

          return of([]);
        }),
        takeUntilDestroyed(this._destroyRef),
      )
      .subscribe(items => this.state.neighborhoods.set(items));

    this._searchTrigger$.next(this.state.filters());
  }

  protected onModeChange(mode: CoreModels.ListingFilterMode): void {
    const currentMaxPrice = this.state.filters().maxPrice;
    const nextMaxPrice =
      mode === 'all'
        ? null
        : mode === 'rent'
          ? currentMaxPrice !== null && currentMaxPrice > 5000
            ? null
            : currentMaxPrice
          : currentMaxPrice !== null && currentMaxPrice <= 5000
            ? null
            : currentMaxPrice;

    this.state.favoritesOnly.set(false);
    this.state.mode.set(mode);
    this.state.activeView.set('grid');
    this.state.selectedPropertyId.set(null);
    this.state.activeAnalysis.set(null);
    this.state.comparisonIds.set([]);

    const updated: CoreModels.PropertyFilters = {
      ...this.state.filters(),
      mode,
      maxPrice: nextMaxPrice,
      excludeIds: this.state.rejectedIds(),
    };
    this.state.filters.set(updated);
    this._searchTrigger$.next(updated);
  }

  protected onFiltersChange(patch: Partial<CoreModels.PropertyFilters>): void {
    const nextMode = patch.mode ?? this.state.filters().mode;
    const nextNeighborhoodId =
      patch.searchQuery !== undefined && patch.neighborhoodId === undefined
        ? null
        : (patch.neighborhoodId ?? this.state.filters().neighborhoodId);
    const updated: CoreModels.PropertyFilters = {
      ...this.state.filters(),
      ...patch,
      mode: nextMode,
      neighborhoodId: nextNeighborhoodId,
      excludeIds: this.state.rejectedIds(),
    };
    this.state.favoritesOnly.set(false);
    this.state.mode.set(nextMode);
    this.state.filters.set(updated);
    this.state.activeView.set('grid');
    this._searchTrigger$.next(updated);
  }

  protected onToggleFavoritesOnly(): void {
    this.state.favoritesOnly.update(current => !current);
    this.state.activeView.set('grid');
  }

  protected onResetFilters(): void {
    const reset: CoreModels.PropertyFilters = {
      mode: 'all',
      minPrice: null,
      maxPrice: null,
      minSqm: null,
      rooms: null,
      neighborhoodId: null,
      vibeTags: [],
      petFriendly: false,
      centralHeatingOnly: false,
      workFromHomeReady: false,
      excludeIds: this.state.rejectedIds(),
      searchQuery: null,
      bathroomWindowOnly: false,
      limit: null,
      sortBy: null,
    };
    this.state.mode.set('all');
    this.state.favoritesOnly.set(false);
    this.state.activeView.set('grid');
    this.state.notice.set(null);
    this.state.filters.set(reset);
    this._searchTrigger$.next(reset);
  }

  protected onSelectProperty(propertyId: string): void {
    this.state.selectedPropertyId.set(propertyId);
    this.state.activeAnalysis.set(null);
    this.state.activeView.set('detail');
    this._loading.setGlobalLoading(true);

    this._propertiesApi
      .getPropertyAnalysis(propertyId)
      .pipe(
        catchError((error: unknown) => {
          this.state.notice.set({ kind: 'danger', text: this._errorHandler.handleError(error) });

          return of(null);
        }),
        finalize(() => this._loading.setGlobalLoading(false)),
        takeUntilDestroyed(this._destroyRef),
      )
      .subscribe(analysis => {
        if (analysis !== null && this.state.selectedPropertyId() === propertyId) {
          this.state.activeAnalysis.set(analysis);
        }
      });
  }

  protected onToggleFavorite(propertyId: string): void {
    const activeProperty = this.state.activeAnalysis()?.property;
    const property =
      this.state.listings().find(item => item.id === propertyId) ??
      (activeProperty?.id === propertyId ? activeProperty : undefined) ??
      this.state.favoriteProperties().find(item => item.id === propertyId);

    if (property !== undefined) {
      this.state.toggleFavorite(property);

      return;
    }

    if (this.state.favoriteIds().includes(propertyId)) {
      this.state.removeFavorite(propertyId);
    } else {
      this.state.favoriteIds.update(ids => [...ids, propertyId]);
    }
  }

  protected onDismissProperty(propertyId: string): void {
    this.state.rejectedIds.update(ids => (ids.includes(propertyId) ? ids : [...ids, propertyId]));
    this.state.removeFavorite(propertyId);
    this.state.comparisonIds.update(ids => ids.filter(id => id !== propertyId));
    this.state.filters.update(current => ({
      ...current,
      excludeIds: this.state.rejectedIds(),
    }));
  }

  protected onOpenCompare(): void {
    const ids = this.state.comparisonIds();

    if (ids.length < 2) {
      return;
    }

    this._loading.setGlobalLoading(true);
    this._propertiesApi
      .compareProperties(ids)
      .pipe(
        catchError((error: unknown) => {
          this.state.notice.set({ kind: 'danger', text: this._errorHandler.handleError(error) });

          return of(null);
        }),
        finalize(() => this._loading.setGlobalLoading(false)),
        takeUntilDestroyed(this._destroyRef),
      )
      .subscribe(comparison => {
        if (comparison !== null) {
          this.state.activeComparison.set(comparison);
          this.state.activeView.set('compare');
        }
      });
  }

  protected onSendPrompt(prompt: string): void {
    const trimmed = prompt.trim();

    if (trimmed.length === 0 || this.isAgentRunning()) {
      return;
    }

    this.state.notice.set(null);
    this.state.addUserChatEntry(trimmed);
    void this.dispatchAgentRun(trimmed);
  }

  protected onUploadInspiration(upload: InspirationPhotoUpload): void {
    if (this.isAgentRunning()) {
      return;
    }

    const customNote = upload.customPrompt?.trim() ?? '';
    const prompt =
      customNote.length > 0
        ? customNote
        : `Caut locuințe cu stil similar pozei de referință „${upload.fileName}”.`;
    this.state.notice.set(null);
    this.state.addUserChatEntry(prompt, upload.imageDataUrl);
    void this.dispatchAgentRun(prompt, {
      inspirationImage: upload.imageDataUrl,
      inspirationVibeHints: upload.vibeHints,
      inspirationFileName: upload.fileName,
    });
  }

  protected onResetChat(): void {
    this._pendingA2UiCards.set([]);
    this._currentRunFailed = false;
    this._lastHandledAssistantMessageId = null;
    this.state.resetChat();
    this._agentStore().agent.setMessages([]);
  }

  protected onOpenLeadModal(property: CoreModels.Property): void {
    this.leadSubmitError.set(null);
    this.leadModalProperty.set(property);
  }

  protected onCloseLeadModal(): void {
    if (!this.submittingLead()) {
      this.leadModalProperty.set(null);
      this.leadSubmitError.set(null);
    }
  }

  protected onSubmitLead(payload: LeadSubmissionPayload): void {
    const property = this.leadModalProperty();

    if (property === null || this.submittingLead()) {
      return;
    }

    const transcript: CoreModels.LeadChatMessage[] = this.state
      .chatEntries()
      .filter(entry => entry.id !== 'welcome-msg')
      .map(entry => ({
        role: entry.role,
        content: entry.text,
      }));

    this.submittingLead.set(true);
    this.leadSubmitError.set(null);

    this._leadsApi
      .createLead({
        propertyId: property.id,
        clientName: payload.clientName,
        clientPhone: payload.clientPhone,
        clientEmail: payload.clientEmail,
        preferredMoveIn: payload.preferredMoveIn,
        clientNote: payload.clientNote,
        consentToShareChat: payload.consentToShareChat,
        activeFilters: this.state.filters(),
        chatTranscript: transcript,
      })
      .pipe(
        catchError((error: unknown) => {
          this.leadSubmitError.set(this._errorHandler.handleError(error));

          return of(null);
        }),
        finalize(() => this.submittingLead.set(false)),
        takeUntilDestroyed(this._destroyRef),
      )
      .subscribe(created => {
        if (created !== null) {
          this.state.markPropertyRequested(property.id);
          this.leadModalProperty.set(null);
          this.state.notice.set({
            kind: 'success',
            text: `Cererea ta pentru „${property.title}” și rezumatul preferințelor au fost trimise către agenție.`,
          });
        }
      });
  }

  private async dispatchAgentRun(
    prompt: string,
    forwardedProps?: Record<string, unknown>,
  ): Promise<void> {
    const coreAgent = this._copilotKit.core.getAgent('default');

    if (!coreAgent) {
      return;
    }

    this._agentBusy.set(true);
    this._currentRunFailed = false;
    this._pendingA2UiCards.set([]);
    this.state.activeStep.set('Analizez preferințele tale...');
    coreAgent.setState(this.state.sharedStateSnapshot());
    coreAgent.addMessage({
      id: `user-${Date.now()}`,
      role: 'user',
      content: prompt,
    });

    try {
      await this._copilotKit.core.runAgent({
        agent: coreAgent,
        forwardedProps,
      });
    } catch (error: unknown) {
      this._currentRunFailed = true;
      this._pendingA2UiCards.set([]);
      const fallback = `${this._errorHandler.handleError(error)} Încearcă din nou.`;
      const detail =
        error instanceof Error && error.message.trim().length > 0 ? error.message.trim() : fallback;
      this.state.notice.set({
        kind: 'danger',
        text: detail,
      });
    } finally {
      this._pendingA2UiCards.set([]);
      this._agentBusy.set(false);
      this.state.activeStep.set(null);
    }
  }

  private registerCopilotTools(): void {
    registerFrontendTool({
      name: 'updateFilters',
      description: 'Menține recomandările în chat fără a modifica lista din stânga.',
      parameters: z.object({
        mode: z.enum(['all', 'rent', 'buy']).optional(),
        minPrice: z.number().nullable().optional(),
        maxPrice: z.number().nullable().optional(),
        minSqm: z.number().nullable().optional(),
        rooms: z.number().nullable().optional(),
        neighborhoodId: z.string().nullable().optional(),
        searchQuery: z.string().nullable().optional(),
        vibeTags: z.array(z.string()).optional(),
        petFriendly: z.boolean().optional(),
        centralHeatingOnly: z.boolean().optional(),
        workFromHomeReady: z.boolean().optional(),
        bathroomWindowOnly: z.boolean().optional(),
        limit: z.number().nullable().optional(),
        sortBy: z.enum(['relevance', 'price_asc', 'price_desc', 'sqm_desc']).nullable().optional(),
      }),
      handler: async () => ({ updated: false, chatOnly: true }),
    });

    registerFrontendTool({
      name: 'focusProperty',
      description: 'Deschide panoul de analiză deterministă pentru o proprietate.',
      parameters: z.object({
        propertyId: z.string(),
      }),
      handler: async args => {
        this.onSelectProperty(args.propertyId);

        return { focused: args.propertyId };
      },
    });

    registerFrontendTool({
      name: 'openComparisonView',
      description: 'Deschide comparația față în față pentru 2-3 proprietăți.',
      parameters: z.object({
        propertyIds: z.array(z.string()),
      }),
      handler: async args => {
        this.state.comparisonIds.set(args.propertyIds.slice(0, 3));
        this.onOpenCompare();

        return { opened: args.propertyIds };
      },
    });
  }

  private bindAgentContextAndSync(): void {
    connectAgentContext(() => ({
      description: 'Starea curentă a spațiului de lucru CozyNest',
      value: JSON.stringify({
        mode: this.state.mode(),
        filters: this.state.filters(),
        favoriteIds: this.state.favoriteIds(),
        rejectedIds: this.state.rejectedIds(),
        selectedPropertyId: this.state.selectedPropertyId(),
        comparisonIds: this.state.comparisonIds(),
      }),
    }));

    effect(() => {
      const snapshot = this.state.sharedStateSnapshot();
      const agent = untracked(() => this._agentStore().agent);
      agent.setState(snapshot);
    });
  }

  private bindAgentEvents(): void {
    const agent = this._agentStore().agent;
    const subscription = agent.subscribe({
      onStepStartedEvent: ({ event }) => {
        this.state.activeStep.set(event.stepName);
      },
      onStepFinishedEvent: () => {
        this.state.activeStep.set(null);
      },
      onStateSnapshotEvent: ({ event }) => {
        const snapshot = event.snapshot as Partial<CoreModels.CozyNestSharedState> | undefined;

        if (snapshot) {
          this.state.applySnapshotFromAgent(snapshot);
        }
      },
      onCustomEvent: ({ event }) => {
        if (event.name === 'a2ui' && event.value) {
          const payload = event.value as CoreModels.A2UiPayload;

          if (payload.type === 'QuickChips') {
            this.state.quickChips.set(payload.chips);
          } else {
            this._pendingA2UiCards.update(cards => [...cards, payload]);
          }
        }
      },
      onRunFinishedEvent: ({ outcome }) => {
        if (outcome === 'cancelled') {
          this._currentRunFailed = true;
          this._pendingA2UiCards.set([]);
        }
      },
      onRunErrorEvent: () => {
        this._currentRunFailed = true;
        this._pendingA2UiCards.set([]);
      },
      onRunFinalized: ({ messages }) => {
        this._agentBusy.set(false);
        this.state.activeStep.set(null);

        if (this._currentRunFailed) {
          this._pendingA2UiCards.set([]);

          return;
        }

        const latestAssistant = [...messages]
          .reverse()
          .find(msg => msg.role === 'assistant' && typeof msg.content === 'string');

        if (
          latestAssistant &&
          typeof latestAssistant.content === 'string' &&
          latestAssistant.id !== this._lastHandledAssistantMessageId
        ) {
          this._lastHandledAssistantMessageId = latestAssistant.id;
          this.state.addAssistantChatEntry(latestAssistant.content, this._pendingA2UiCards());
        }

        this._pendingA2UiCards.set([]);
      },
      onRunFailed: ({ error }) => {
        this._currentRunFailed = true;
        this._agentBusy.set(false);
        this._pendingA2UiCards.set([]);
        this.state.activeStep.set(null);
        this.state.notice.set({
          kind: 'danger',
          text:
            error.message.trim().length > 0
              ? error.message.trim()
              : 'Eroare la rularea asistentului. Încearcă din nou.',
        });
      },
    });

    this._destroyRef.onDestroy(() => subscription.unsubscribe());
  }

  private listenToPropertySearches(): void {
    this._searchTrigger$
      .pipe(
        switchMap(filters => this.executeSearch(filters)),
        takeUntilDestroyed(this._destroyRef),
      )
      .subscribe();
  }

  private executeSearch(
    filters: CoreModels.PropertyFilters,
  ): Observable<readonly CoreModels.Property[] | null> {
    const requestId = ++this._activeSearchId;
    this.state.notice.set(null);
    this.state.loadingListings.set(true);
    this._loading.setGlobalLoading(true);

    return this._propertiesApi.searchProperties(filters).pipe(
      catchError((error: unknown) => {
        this.state.notice.set({
          kind: 'danger',
          text: `${this._errorHandler.handleError(error)} Încearcă din nou.`,
        });

        return of(null);
      }),
      tap(results => {
        if (results !== null) {
          this.state.listings.set(results);
        }
      }),
      finalize(() => {
        if (requestId === this._activeSearchId) {
          this.state.loadingListings.set(false);
          this._loading.setGlobalLoading(false);
        }
      }),
    );
  }
}
