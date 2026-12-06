import {
  ChangeDetectionStrategy,
  Component,
  HostListener,
  computed,
  input,
  output,
  signal,
} from '@angular/core';
import { formatEurAmount } from '@App/features/explore/helpers/price-format.helper';
import type { CoreModels } from '@Core/models';
import { CnButtonComponent } from '@Ui/index';

export interface LeadSubmissionPayload {
  readonly clientName: string;
  readonly clientPhone: string | null;
  readonly clientEmail: string | null;
  readonly preferredMoveIn: string | null;
  readonly clientNote: string | null;
  readonly consentToShareChat: boolean;
}

@Component({
  selector: 'cn-lead-request-modal-view',
  imports: [CnButtonComponent],
  templateUrl: './lead-request-modal.view.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnLeadModal',
  },
})
export class CnLeadRequestModalView {
  public readonly property = input.required<CoreModels.Property>();
  public readonly chatMessageCount = input<number>(0);
  public readonly submitting = input<boolean>(false);
  public readonly errorMessage = input<string | null>(null);

  public readonly submitLead = output<LeadSubmissionPayload>();
  public readonly closeModal = output<void>();

  protected readonly clientName = signal<string>('');
  protected readonly clientPhone = signal<string>('');
  protected readonly clientEmail = signal<string>('');
  protected readonly preferredMoveIn = signal<string>('');
  protected readonly clientNote = signal<string>('');
  protected readonly consentToShareChat = signal<boolean>(true);
  protected readonly validationError = signal<string | null>(null);

  protected readonly formattedPrice = computed(() => {
    const item = this.property();

    return `${formatEurAmount(item.price)} €`;
  });

  protected readonly displayedError = computed(() => this.validationError() ?? this.errorMessage());

  @HostListener('document:keydown.escape')
  protected onEscape(): void {
    if (!this.submitting()) {
      this.closeModal.emit();
    }
  }

  protected onScrimClick(): void {
    if (!this.submitting()) {
      this.closeModal.emit();
    }
  }

  protected onConsentChange(event: Event): void {
    const target = event.target as HTMLInputElement | null;
    this.consentToShareChat.set(target?.checked ?? false);
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();

    if (this.submitting()) {
      return;
    }

    const trimmedName = this.clientName().trim();
    const trimmedPhone = this.clientPhone().trim();
    const trimmedEmail = this.clientEmail().trim();

    if (trimmedName.length === 0) {
      this.validationError.set('Te rog completează numele tău.');

      return;
    }

    if (trimmedPhone.length === 0 && trimmedEmail.length === 0) {
      this.validationError.set('Introdu cel puțin un număr de telefon sau o adresă de email.');

      return;
    }

    if (
      trimmedEmail.length > 0 &&
      (!trimmedEmail.includes('@') || trimmedEmail.startsWith('@') || trimmedEmail.endsWith('@'))
    ) {
      this.validationError.set('Adresa de email introdusă nu pare validă.');

      return;
    }

    if (!this.consentToShareChat()) {
      this.validationError.set(
        'Confirmă acordul pentru a trimite preferințele și conversația către agent.',
      );

      return;
    }

    this.validationError.set(null);
    this.submitLead.emit({
      clientName: trimmedName,
      clientPhone: trimmedPhone.length > 0 ? trimmedPhone : null,
      clientEmail: trimmedEmail.length > 0 ? trimmedEmail : null,
      preferredMoveIn:
        this.preferredMoveIn().trim().length > 0 ? this.preferredMoveIn().trim() : null,
      clientNote: this.clientNote().trim().length > 0 ? this.clientNote().trim() : null,
      consentToShareChat: true,
    });
  }
}
