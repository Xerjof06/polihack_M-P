import { Injectable, computed, signal } from '@angular/core';
import { environment } from '@Core/config/environment';
import { CoreConstants } from '@Core/constants';

@Injectable({ providedIn: 'root' })
export class BmwDataModeService {
  private readonly _useMockMode = signal<boolean>(environment.useMocks);
  private readonly _isGlobalLoading = signal<boolean>(false);
  private readonly _lastCorrelationId = signal<string | null>(null);

  public readonly useMockMode = this._useMockMode.asReadonly();
  public readonly isGlobalLoading = this._isGlobalLoading.asReadonly();
  public readonly lastCorrelationId = this._lastCorrelationId.asReadonly();
  public readonly modeLabel = computed(() =>
    this._useMockMode() ? CoreConstants.DATA_MODE.Mock : CoreConstants.DATA_MODE.Live,
  );

  public toggleMode(): void {
    this._useMockMode.update(value => !value);
  }

  public setGlobalLoading(loading: boolean): void {
    this._isGlobalLoading.set(loading);
  }

  public recordCorrelationId(id: string | null): void {
    if (id !== null && id.trim() !== '') {
      this._lastCorrelationId.set(id.trim());
    }
  }
}
