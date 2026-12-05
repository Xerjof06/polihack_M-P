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
  selector: 'cn-notice',
  templateUrl: './notice.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnNotice',
    '[class.cnNotice--info]': "kind() === 'info'",
    '[class.cnNotice--success]': "kind() === 'success'",
    '[class.cnNotice--warning]': "kind() === 'warning'",
    '[class.cnNotice--danger]': "kind() === 'danger'",
    '[class.is-dismissed]': 'dismissed()',
    '[attr.role]': "kind() === 'danger' ? 'alert' : 'status'",
    '[attr.hidden]': "dismissed() ? '' : null",
  },
})
export class CnNoticeComponent {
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
