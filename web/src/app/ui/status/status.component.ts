import { ChangeDetectionStrategy, Component, computed, model } from '@angular/core';
import { StatusKind } from '../ui.types';

const STATUS_KINDS: readonly StatusKind[] = ['neutral', 'success', 'warning', 'danger'];

@Component({
  selector: 'bmw-status',
  templateUrl: './status.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwStatus',
    '[class.bmwStatus--neutral]': "shownKind() === 'neutral'",
    '[class.bmwStatus--success]': "shownKind() === 'success'",
    '[class.bmwStatus--warning]': "shownKind() === 'warning'",
    '[class.bmwStatus--danger]': "shownKind() === 'danger'",
  },
})
export class BmwStatusComponent {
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
