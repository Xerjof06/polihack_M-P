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
  registerHumanInTheLoop,
} from '@copilotkit/angular';
import { Observable, Subject, of } from 'rxjs';
import { catchError, finalize, switchMap, tap } from 'rxjs/operators';
import { z } from 'zod';
import {
  CnAssistantDockView,
  InspirationPhotoUpload,
  ViewingApprovalSubmission,
} from '@App/features/explore/pages/explore/views/assistant-dock/assistant-dock.view';
import { CnFilterBarView } from '@App/features/explore/pages/explore/views/filter-bar/filter-bar.view';
import { CnPropertyCompareView } from '@App/features/explore/pages/explore/views/property-compare/property-compare.view';
import { CnPropertyDetailView } from '@App/features/explore/pages/explore/views/property-detail/property-detail.view';
import { CnPropertyGridView } from '@App/features/explore/pages/explore/views/property-grid/property-grid.view';
import { CnViewingConfirmToolComponent } from '@App/features/explore/pages/explore/views/viewing-confirm-tool/viewing-confirm-tool.component';
import { CnWorkspaceStateService } from '@App/features/explore/services/workspace-state.service';
import type { CoreModels } from '@Core/models';
import { CnErrorHandlerService } from '@Core/services/error-handler.service';
import { CnLoadingService } from '@Core/services/loading.service';
import { CnPropertiesApiService } from '@Core/services/properties-api.service';
import { CnViewingsApiService } from '@Core/services/viewings-api.service';
import { CnNoticeComponent } from '@Ui/index';

@Component({
  selector: 'cn-explore-page',
  providers: [CnWorkspaceStateService],
  imports: [
    CnNoticeComponent,
    CnFilterBarView,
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
  private readonly _viewingsApi = inject(CnViewingsApiService);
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
  protected readonly isAgentRunning = computed(
    () => this._agentBusy() || this._agentStore().isRunning(),
  );
  protected readonly viewingBusy = signal<boolean>(false);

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

    this._viewingsApi
      .getViewings()
      .pipe(
        catchError(() => of([])),
        takeUntilDestroyed(this._destroyRef),
      )
      .subscribe(items => this.state.scheduledViewings.set(items));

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
    const updated: CoreModels.PropertyFilters = {
      ...this.state.filters(),
      ...patch,
      mode: nextMode,
      excludeIds: this.state.rejectedIds(),
    };
    this.state.mode.set(nextMode);
    this.state.filters.set(updated);
    this.state.activeView.set('grid');
    this._searchTrigger$.next(updated);
  }

  protected onResetFilters(): void {
    const reset: CoreModels.PropertyFilters = {
      mode: 'all',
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
    this.state.favoriteIds.update(ids =>
      ids.includes(propertyId) ? ids.filter(id => id !== propertyId) : [...ids, propertyId],
    );
  }

  protected onToggleCompare(propertyId: string): void {
    this.state.comparisonIds.update(ids => {
      if (ids.includes(propertyId)) {
        return ids.filter(id => id !== propertyId);
      }

      if (ids.length >= 3) {
        return [...ids.slice(1), propertyId];
      }

      return [...ids, propertyId];
    });
  }

  protected onDismissProperty(propertyId: string): void {
    this.state.rejectedIds.update(ids => (ids.includes(propertyId) ? ids : [...ids, propertyId]));
    this.state.favoriteIds.update(ids => ids.filter(id => id !== propertyId));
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

  protected onRequestViewing(propertyId: string): void {
    const listing = this.state.listings().find(item => item.id === propertyId);
    const analysis = this.state.activeAnalysis();

    if (!listing) {
      return;
    }

    const tomorrow = new Date(Date.now() + 86_400_000);
    tomorrow.setHours(17, 0, 0, 0);
    const fairPrice = analysis?.property.id === propertyId ? analysis.fairPrice : null;
    const suggestedPrice =
      fairPrice && fairPrice.deltaPercent > 4 ? fairPrice.suggestedNegotiationTarget : null;
    const unit = listing.mode === 'rent' ? 'EUR/lună' : 'EUR';

    const messageToOwner =
      suggestedPrice !== null
        ? `Bună ziua! Sunt interesat(ă) de „${listing.title}” în ${listing.neighborhoodName}. Doresc să programăm o vizionare și propunem o ofertă de ${suggestedPrice} ${unit} pe termen lung.`
        : `Bună ziua! Sunt interesat(ă) de apartamentul „${listing.title}” din ${listing.neighborhoodName} și aș dori să stabilim o vizionare.`;

    this.state.pendingViewingDraft.set({
      propertyId: listing.id,
      propertyTitle: listing.title,
      listingPrice: listing.price,
      suggestedPrice,
      proposedDateTime: tomorrow.toISOString(),
      messageToOwner,
    });
    this.state.assistantOpen.set(true);
  }

  protected onApproveViewing(submission: ViewingApprovalSubmission): void {
    this.viewingBusy.set(true);

    this._viewingsApi
      .createViewing({
        propertyId: submission.propertyId,
        userId: 'home-seeker-cluj',
        proposedDateTime: submission.proposedDateTime,
        proposedPrice: submission.proposedPrice,
        messageToOwner: submission.messageToOwner,
      })
      .pipe(
        catchError((error: unknown) => {
          this.state.notice.set({ kind: 'danger', text: this._errorHandler.handleError(error) });

          return of(null);
        }),
        finalize(() => this.viewingBusy.set(false)),
        takeUntilDestroyed(this._destroyRef),
      )
      .subscribe(created => {
        if (created !== null) {
          this.state.scheduledViewings.update(items => [created, ...items]);
          this.state.pendingViewingDraft.set(null);
          this.state.notice.set({
            kind: 'success',
            text: `Vizionare confirmată pentru ${created.propertyTitle}.`,
          });
          this.state.addAssistantChatEntry(
            `Vizionarea pentru **${created.propertyTitle}** a fost aprobată și salvată în baza PostgreSQL!`,
          );
        }
      });
  }

  protected onCancelViewing(): void {
    this.state.pendingViewingDraft.set(null);
    this.state.addAssistantChatEntry('Am anulat cererea de vizionare înainte de trimitere.');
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

    const prompt = `Am încărcat poza „${upload.fileName}” de inspirație. Caută apartamente cu vibe: ${upload.vibeHints.join(', ')}.`;
    this.state.notice.set(null);
    this.state.addUserChatEntry(prompt, upload.imageDataUrl);
    void this.dispatchAgentRun(prompt, {
      inspirationImage: upload.imageDataUrl,
      inspirationVibeHints: upload.vibeHints,
    });
  }

  protected onResetChat(): void {
    this._pendingA2UiCards.set([]);
    this._currentRunFailed = false;
    this._lastHandledAssistantMessageId = null;
    this.state.resetChat();
    this._agentStore().agent.setMessages([]);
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
      description: 'Actualizează filtrele de căutare și lista de proprietăți afișate.',
      parameters: z.object({
        mode: z.enum(['all', 'rent', 'buy']).optional(),
        maxPrice: z.number().nullable().optional(),
        rooms: z.number().nullable().optional(),
        neighborhoodId: z.string().nullable().optional(),
        vibeTags: z.array(z.string()).optional(),
        petFriendly: z.boolean().optional(),
        centralHeatingOnly: z.boolean().optional(),
        workFromHomeReady: z.boolean().optional(),
      }),
      handler: async args => {
        this.onFiltersChange({
          mode: args.mode ?? this.state.mode(),
          maxPrice: args.maxPrice ?? this.state.filters().maxPrice,
          rooms: args.rooms ?? null,
          neighborhoodId: args.neighborhoodId ?? null,
          vibeTags: args.vibeTags ?? [],
          petFriendly: args.petFriendly ?? false,
          centralHeatingOnly: args.centralHeatingOnly ?? false,
          workFromHomeReady: args.workFromHomeReady ?? false,
        });

        return { updated: true };
      },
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

    registerFrontendTool({
      name: 'highlightRedFlags',
      description: 'Evidențiază semnalele de risc ascunse ale unui apartament.',
      parameters: z.object({
        propertyId: z.string(),
        redFlags: z.array(z.string()).optional(),
      }),
      handler: async args => {
        this.state.highlightedRedFlagPropertyId.set(args.propertyId);
        this.onSelectProperty(args.propertyId);

        return { highlighted: args.propertyId };
      },
    });

    registerHumanInTheLoop({
      name: 'confirmViewingBooking',
      description: 'Solicită aprobarea utilizatorului (HITL) înainte de salvarea vizionării.',
      parameters: z.object({
        propertyId: z.string(),
        propertyTitle: z.string(),
        listingPrice: z.number(),
        suggestedPrice: z.number().nullable(),
        proposedDateTime: z.string(),
        messageToOwner: z.string(),
      }),
      component: CnViewingConfirmToolComponent,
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
          } else if (payload.type === 'ViewingConfirmationForm') {
            this.state.pendingViewingDraft.set(payload.draft);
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
