import { Routes } from '@angular/router';
import { CnRootComponent } from '@Core/layouts/root/root.component';

export const ROUTES: Routes = [
  {
    path: '',
    component: CnRootComponent,
    children: [
      {
        path: '',
        loadChildren: () =>
          import('@App/features/explore/explore.routes').then(m => m.EXPLORE_ROUTES),
      },
      {
        path: 'agency',
        loadChildren: () => import('@App/features/agency/agency.routes').then(m => m.AGENCY_ROUTES),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
