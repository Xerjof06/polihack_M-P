import {
  ChangeDetectionStrategy,
  Component,
  booleanAttribute,
  input,
  model,
  signal,
} from '@angular/core';
import { NoticeKind } from '../ui.types';

@Component({
  selector: 'bmw-notice',
  templateUrl: './notice.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwNotice',
    '[class.bmwNotice--info]': "kind() === 'info'",
    '[class.bmwNotice--success]': "kind() === 'success'",
    '[class.bmwNotice--warning]': "kind() === 'warning'",
    '[class.bmwNotice--danger]': "kind() === 'danger'",
    '[class.is-dismissed]': 'dismissed()',
    '[attr.role]': "kind() === 'danger' ? 'alert' : 'status'",
    '[attr.hidden]': "dismissed() ? '' : null",
  },
})
export class BmwNoticeComponent {
  public readonly kind = model<NoticeKind>('info');
  public readonly dismissible = input<boolean, unknown>(false, { transform: booleanAttribute });

  protected readonly shownText = signal<string | null>(null);
  protected readonly dismissed = signal(false);

  public show(kind: NoticeKind, text: string): void {
    this.kind.set(kind);
    this.shownText.set(text);
    this.dismissed.set(false);
  }

  public clear(): void {
    this.dismissed.set(true);
  }
}
