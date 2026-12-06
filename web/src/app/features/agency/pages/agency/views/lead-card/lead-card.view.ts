import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { formatEurAmount } from '@Shared/helpers/price-format.helper';
import type { CoreModels } from '@Core/models';

export interface LeadStatusChangeEvent {
  readonly id: string;
  readonly status: CoreModels.LeadStatus;
}

@Component({
  selector: 'cn-lead-card-view',
  imports: [],
  templateUrl: './lead-card.view.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnLeadCard',
  },
})
export class CnLeadCardView {
  public readonly lead = input.required<CoreModels.PreQualifiedLead>();
  public readonly updating = input<boolean>(false);

  public readonly statusChange = output<LeadStatusChangeEvent>();

  protected readonly chatExpanded = signal<boolean>(false);

  protected readonly formattedPropertyPrice = computed(
    () => `${formatEurAmount(this.lead().propertyPrice)} €`,
  );

  protected readonly qualificationLine = computed(() => {
    const item = this.lead();
    const parts: string[] = [`Match ${item.matchScore}%`];

    if (item.budgetMaxEur !== null && item.budgetMaxEur > 0) {
      parts.push(`Buget ${formatEurAmount(item.budgetMaxEur)} €`);
    }

    const summaryPrefs: string[] = [];

    if (item.desiredRooms !== null && item.desiredRooms > 0) {
      summaryPrefs.push(item.desiredRooms === 1 ? '1 cameră' : `${item.desiredRooms} camere`);
    }

    if (item.keyPreferences.length > 0) {
      summaryPrefs.push(...item.keyPreferences.slice(0, 2).map(pref => pref.toLowerCase()));
    }

    if (item.preferredMoveIn !== null && item.preferredMoveIn.trim().length > 0) {
      summaryPrefs.push(item.preferredMoveIn.trim().toLowerCase());
    }

    if (summaryPrefs.length > 0) {
      parts.push(`Caută ${summaryPrefs.join(', ')}`);
    }

    parts.push(item.readinessLabel);

    return parts.join(' · ');
  });

  protected readonly statusLabel = computed(() => {
    switch (this.lead().status) {
      case 'new':
        return 'Lead nou';
      case 'contacted':
        return 'Contactat';
      case 'scheduled':
        return 'Vizionare programată';
      case 'archived':
        return 'Arhivat';
    }
  });

  protected readonly modeLabel = computed(() =>
    this.lead().propertyMode === 'rent' ? 'Închiriere' : 'Cumpărare',
  );

  protected readonly formattedDate = computed(() => {
    const parsed = new Date(this.lead().createdAtUtc);

    if (Number.isNaN(parsed.getTime())) {
      return '';
    }

    return parsed.toLocaleString('ro-RO', {
      day: '2-digit',
      month: 'short',
      hour: '2-digit',
      minute: '2-digit',
    });
  });

  protected toggleChat(): void {
    this.chatExpanded.update(open => !open);
  }

  protected onSetStatus(status: CoreModels.LeadStatus): void {
    if (this.lead().status !== status && !this.updating()) {
      this.statusChange.emit({ id: this.lead().id, status });
    }
  }
}
