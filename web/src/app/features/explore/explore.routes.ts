import { Routes } from '@angular/router';
import { CnMockPropertiesApiService } from '@App/features/explore/services/mock-properties-api.service';
import { CnPropertiesApiService } from '@Core/services/properties-api.service';

export const EXPLORE_ROUTES: Routes = [
  {
    path: '',
    providers: [{ provide: CnPropertiesApiService, useClass: CnMockPropertiesApiService }],
    loadComponent: () =>
      import('@App/features/explore/pages/explore/explore.page').then(m => m.CnExplorePage),
  },
];
