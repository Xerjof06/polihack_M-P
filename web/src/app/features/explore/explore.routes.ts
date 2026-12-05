import { Routes } from '@angular/router';

export const EXPLORE_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('@App/features/explore/pages/explore/explore.page').then(m => m.CnExplorePage),
  },
];
