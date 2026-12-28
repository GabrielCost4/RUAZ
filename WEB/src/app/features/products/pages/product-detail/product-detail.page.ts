import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { SessionStore } from '../../../../core/stores/session.store';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import {
  PRODUCTS_CATEGORY_LABELS,
  ProductsCategory,
} from '../../../../shared/enums/products-category.enum';
import { StatusProduct } from '../../../../shared/enums/status-product.enum';
import { ProductResponse } from '../../models/product-response.model';
import { ProductsApiService } from '../../services/products-api.service';

@Component({
  selector: 'app-product-detail-page',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, AnimateIconComponent],
  templateUrl: './product-detail.page.html',
  styleUrl: './product-detail.page.scss',
})
export class ProductDetailPage implements OnInit {
  private readonly productsApi = inject(ProductsApiService);
  private readonly sessionStore = inject(SessionStore);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly statuses = StatusProduct;
  readonly product = signal<ProductResponse | null>(null);
  readonly loading = signal(false);
  readonly deleting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.route.paramMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => {
        const id = params.get('id');
        if (!id) {
          this.errorMessage.set('Produto inválido.');
          return;
        }

        this.loadProduct(id);
      });
  }

  private loadProduct(id: string): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.productsApi
      .getById(id)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => this.product.set(result),
        error: (err: unknown) => {
          this.product.set(null);
          this.errorMessage.set(
            extractApiErrorMessage(err, 'Não foi possível carregar os detalhes do produto.')
          );
        },
      });
  }

  categoryLabel(category: ProductsCategory): string {
    return PRODUCTS_CATEGORY_LABELS[category] ?? 'Produto';
  }

  canDelete(product: ProductResponse): boolean {
    return (
      product.ownerId === this.sessionStore.userId() ||
      this.sessionStore.role() === 'Admin'
    );
  }

  buyProduct(product: ProductResponse): void {
    void this.router.navigate(['/orders'], {
      queryParams: {
        productId: product.id,
        title: product.title,
        price: product.price,
      },
    });
  }

  deleteProduct(product: ProductResponse): void {
    if (this.deleting()) {
      return;
    }

    this.deleting.set(true);
    this.errorMessage.set(null);

    this.productsApi
      .delete(product.id)
      .pipe(finalize(() => this.deleting.set(false)))
      .subscribe({
        next: () => void this.router.navigate(['/products']),
        error: (err: unknown) => {
          this.errorMessage.set(
            extractApiErrorMessage(err, 'Não foi possível excluir o produto.')
          );
        },
      });
  }
}
