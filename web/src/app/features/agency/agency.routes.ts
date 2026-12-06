import { Routes } from '@angular/router';

export const AGENCY_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('@App/features/agency/pages/agency/agency.page').then(m => m.CnAgencyPage),
  },
];
