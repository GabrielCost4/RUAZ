import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, DestroyRef, HostListener, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { SessionStore } from '../../../../core/stores/session.store';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import {
  PRODUCT_REPORT_REASON_LABELS,
  ProductReportReason,
} from '../../../../shared/enums/product-report-reason.enum';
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
  imports: [CurrencyPipe, DatePipe, ReactiveFormsModule, RouterLink, AnimateIconComponent],
  templateUrl: './product-detail.page.html',
  styleUrl: './product-detail.page.scss',
})
export class ProductDetailPage implements OnInit {
  private readonly productsApi = inject(ProductsApiService);
  private readonly sessionStore = inject(SessionStore);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);

  readonly statuses = StatusProduct;
  readonly reasonOptions: ReadonlyArray<{ value: ProductReportReason; label: string }> = [
    { value: ProductReportReason.InappropriateContent, label: PRODUCT_REPORT_REASON_LABELS[ProductReportReason.InappropriateContent] },
    { value: ProductReportReason.Counterfeit, label: PRODUCT_REPORT_REASON_LABELS[ProductReportReason.Counterfeit] },
    { value: ProductReportReason.Fraud, label: PRODUCT_REPORT_REASON_LABELS[ProductReportReason.Fraud] },
    { value: ProductReportReason.WrongCategory, label: PRODUCT_REPORT_REASON_LABELS[ProductReportReason.WrongCategory] },
    { value: ProductReportReason.Other, label: PRODUCT_REPORT_REASON_LABELS[ProductReportReason.Other] },
  ];

  readonly product = signal<ProductResponse | null>(null);
  readonly selectedSizeId = signal<string | null>(null);
  readonly loading = signal(false);

  readonly selectedSize = computed(() => {
    const item = this.product();
    const id = this.selectedSizeId();
    if (!item || !id) {
      return null;
    }

    return item.sizes.find((s) => s.id === id) ?? null;
  });
  readonly deleting = signal(false);
  readonly reporting = signal(false);
  readonly reportModalOpen = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly reportSuccessMessage = signal<string | null>(null);
  readonly reportModalError = signal<string | null>(null);

  readonly reportForm = this.fb.nonNullable.group({
    reason: [ProductReportReason.InappropriateContent, [Validators.required]],
    details: ['', [Validators.maxLength(500)]],
  });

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

  @HostListener('document:keydown.escape')
  onEscapeKey(): void {
    if (this.reportModalOpen() && !this.reporting()) {
      this.closeReportModal();
    }
  }

  private loadProduct(id: string): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.reportSuccessMessage.set(null);

    this.productsApi
      .getById(id)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.product.set(result);
          const firstAvailable = (result.sizes ?? []).find((s) => s.stock > 0);
          this.selectedSizeId.set(firstAvailable?.id ?? result.sizes?.[0]?.id ?? null);
        },
        error: (err: unknown) => {
          this.product.set(null);
          this.selectedSizeId.set(null);
          this.errorMessage.set(
            extractApiErrorMessage(err, 'Não foi possível carregar os detalhes do produto.')
          );
        },
      });
  }

  categoryLabel(category: ProductsCategory): string {
    return PRODUCTS_CATEGORY_LABELS[category] ?? 'Produto';
  }

  isOwner(product: ProductResponse): boolean {
    return product.ownerId === this.sessionStore.userId();
  }

  isAdmin(): boolean {
    return this.sessionStore.role() === 'Admin';
  }

  canDelete(product: ProductResponse): boolean {
    return this.isOwner(product) || this.isAdmin();
  }

  canReport(product: ProductResponse): boolean {
    return !this.isOwner(product) && !this.isAdmin();
  }

  openReportModal(): void {
    this.reportForm.reset({
      reason: ProductReportReason.InappropriateContent,
      details: '',
    });
    this.reportModalError.set(null);
    this.reportSuccessMessage.set(null);
    this.reportModalOpen.set(true);
  }

  closeReportModal(): void {
    if (this.reporting()) {
      return;
    }

    this.reportModalOpen.set(false);
    this.reportModalError.set(null);
  }

  submitReport(product: ProductResponse): void {
    if (this.reportForm.invalid || this.reporting()) {
      this.reportForm.markAllAsTouched();
      return;
    }

    const raw = this.reportForm.getRawValue();
    this.reporting.set(true);
    this.reportModalError.set(null);

    this.productsApi
      .report(product.id, {
        reason: Number(raw.reason) as ProductReportReason,
        details: raw.details.trim() || null,
      })
      .pipe(finalize(() => this.reporting.set(false)))
      .subscribe({
        next: () => {
          this.reportModalOpen.set(false);
          this.reportSuccessMessage.set('Denúncia enviada para análise da moderação.');
        },
        error: (err: unknown) => {
          this.reportModalError.set(
            extractApiErrorMessage(err, 'Não foi possível enviar a denúncia.')
          );
        },
      });
  }

  selectSize(sizeId: string): void {
    this.selectedSizeId.set(sizeId);
  }

  buyProduct(product: ProductResponse): void {
    if (this.isOwner(product)) {
      return;
    }

    const chosen = this.selectedSize();
    if (!chosen || chosen.stock <= 0) {
      this.errorMessage.set('Selecione um tamanho disponível antes de comprar.');
      return;
    }

    void this.router.navigate(['/orders'], {
      queryParams: {
        productId: product.id,
        productSizeId: chosen.id,
        size: chosen.size,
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
