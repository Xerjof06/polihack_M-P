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
    ],
  },
  { path: '**', redirectTo: '' },
];
