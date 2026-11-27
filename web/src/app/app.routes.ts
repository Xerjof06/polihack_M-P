import { Routes } from '@angular/router';
import { BmwRootComponent } from '@Core/layouts/root/root.component';

export const ROUTES: Routes = [
  {
    path: '',
    component: BmwRootComponent,
    children: [
      {
        path: '',
        loadChildren: () =>
          import('@App/features/dashboard/dashboard.routes').then(m => m.DASHBOARD_ROUTES),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
