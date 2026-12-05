import { ChangeDetectionStrategy, Component, computed, model } from '@angular/core';
import { StatusKind } from '../ui.types';

const STATUS_KINDS: readonly StatusKind[] = ['neutral', 'success', 'warning', 'danger'];

@Component({
  selector: 'cn-status',
  templateUrl: './status.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnStatus',
    '[class.cnStatus--neutral]': "shownKind() === 'neutral'",
    '[class.cnStatus--success]': "shownKind() === 'success'",
    '[class.cnStatus--warning]': "shownKind() === 'warning'",
    '[class.cnStatus--danger]': "shownKind() === 'danger'",
  },
})
export class CnStatusComponent {
  public readonly kind = model<StatusKind>('neutral');
  public readonly label = model<string>('');

  protected readonly shownKind = computed<StatusKind>(() =>
    STATUS_KINDS.includes(this.kind()) ? this.kind() : 'neutral',
  );

  public set(kind: StatusKind, label: string): void {
    this.kind.set(kind);
    this.label.set(label);
  }
}
