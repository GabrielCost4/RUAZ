import { Routes } from '@angular/router';

export const PRODUCTS_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/product-catalog/product-catalog.page').then((m) => m.ProductCatalogPage),
  },
];
