import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class BmwLoadingService {
  private readonly _isGlobalLoading = signal(false);

  public readonly isGlobalLoading = this._isGlobalLoading.asReadonly();

  public setGlobalLoading(loading: boolean): void {
    this._isGlobalLoading.set(loading);
  }
}
