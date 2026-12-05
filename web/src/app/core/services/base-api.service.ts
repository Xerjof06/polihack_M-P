import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

@Injectable()
export abstract class CnBaseApiService {
  protected readonly http = inject(HttpClient);
}
