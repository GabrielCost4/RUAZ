import { CurrencyPipe } from '@angular/common';
import {
  Component,
  DestroyRef,
  ElementRef,
  inject,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { distinctUntilChanged, finalize, map } from 'rxjs';
import { SessionStore } from '../../../../core/stores/session.store';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import {
  PRODUCTS_CATEGORY_LABELS,
  PRODUCTS_CATEGORY_OPTIONS,
  ProductsCategory,
} from '../../../../shared/enums/products-category.enum';
import { StatusProduct } from '../../../../shared/enums/status-product.enum';
import { ProductResponse } from '../../models/product-response.model';
import { ProductsApiService } from '../../services/products-api.service';

interface HeroSlide {
  id: string;
  eyebrow: string;
  titleTop: string;
  titleBottom: string;
  description: string;
  ctaLabel: string;
  action: 'catalog' | 'streetwear' | 'available';
  watermark: string;
  code: string;
  bgClass: string;
}

@Component({
  selector: 'app-product-catalog-page',
  standalone: true,
  imports: [CurrencyPipe, RouterLink, AnimateIconComponent],
  templateUrl: './product-catalog.page.html',
  styleUrl: './product-catalog.page.scss',
})
export class ProductCatalogPage implements OnInit {
  private readonly productsApi = inject(ProductsApiService);
  private readonly sessionStore = inject(SessionStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly heroCarousel = viewChild<ElementRef<HTMLElement>>('heroCarousel');
  private readonly catalogSection = viewChild<ElementRef<HTMLElement>>('catalogSection');

  private autoplayTimer: ReturnType<typeof setInterval> | null = null;

  readonly heroSlides: ReadonlyArray<HeroSlide> = [
    {
      id: 'catalog',
      eyebrow: 'Catálogo',
      titleTop: 'Novidades',
      titleBottom: 'na vitrine',
      description: 'Confira as peças mais recentes disponíveis na loja.',
      ctaLabel: 'Explorar catálogo',
      action: 'catalog',
      watermark: 'RUAZ',
      code: '01 / 03',
      bgClass: 'bg-gradient-to-br from-[#0a0a0b] via-[#131317] to-[#1d0b0a]',
    },
    {
      id: 'moletons',
      eyebrow: 'Categoria',
      titleTop: 'Linha',
      titleBottom: 'Moletons',
      description: 'Moletons disponíveis na vitrine com grade completa de tamanhos.',
      ctaLabel: 'Ver Moletons',
      action: 'streetwear',
      watermark: 'RUAZ',
      code: '02 / 03',
      bgClass: 'bg-gradient-to-br from-[#160909] via-[#0d0d10] to-[#0a0a0b]',
    },
    {
      id: 'available',
      eyebrow: 'Estoque',
      titleTop: 'Pronta',
      titleBottom: 'entrega',
      description: 'Filtre apenas os itens com unidades disponíveis agora.',
      ctaLabel: 'Ver disponíveis',
      action: 'available',
      watermark: 'LOJA',
      code: '03 / 03',
      bgClass: 'bg-gradient-to-br from-[#0b0b0d] via-[#140d0e] to-[#210908]',
    },
  ];

  private readonly categoryImages: Partial<Record<ProductsCategory, string>> = {
    [ProductsCategory.Camisetas]: '/images/categories/camisetas.jpg',
  };

  readonly activeSlide = signal(0);
  readonly categories = ProductsCategory;
  readonly categoryOptions: ReadonlyArray<{
    value: ProductsCategory | null;
    label: string;
    short: string;
    imageUrl: string | null;
  }> = [
    { value: null, label: 'Todos', short: 'ALL', imageUrl: null },
    ...PRODUCTS_CATEGORY_OPTIONS.map((cat) => ({
      value: cat.value,
      label: cat.label,
      short: cat.label.slice(0, 3).toUpperCase(),
      imageUrl: this.categoryImages[cat.value] ?? null,
    })),
  ];
  readonly statuses = StatusProduct;

  readonly products = signal<ProductResponse[]>([]);
  readonly searchQuery = signal('');
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly page = signal(1);
  readonly totalPages = signal(1);
  readonly selectedCategory = signal<ProductsCategory | null>(null);
  readonly selectedStatus = signal<StatusProduct | null>(null);

  ngOnInit(): void {
    this.route.queryParamMap
      .pipe(
        map((params) => (params.get('q') ?? '').trim()),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((term) => {
        this.searchQuery.set(term);
        this.page.set(1);
        this.loadProducts();
      });

    this.startAutoplay();
    this.destroyRef.onDestroy(() => this.stopAutoplay());
  }

  loadProducts(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.productsApi
      .getAll({
        page: this.page(),
        pageSize: 12,
        category: this.selectedCategory(),
        status: this.selectedStatus(),
        search: this.searchQuery() || null,
      })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.products.set(result.items);
          this.totalPages.set(Math.max(1, result.totalPages));
        },
        error: (err: unknown) => {
          this.errorMessage.set(extractApiErrorMessage(err, 'Erro ao carregar o catálogo de produtos.'));
        },
      });
  }

  setCategory(category: ProductsCategory | null): void {
    this.selectedCategory.set(category);
    this.page.set(1);
    this.loadProducts();
  }

  setStatus(status: StatusProduct | null): void {
    this.selectedStatus.set(status);
    this.page.set(1);
    this.loadProducts();
  }

  clearSearch(): void {
    void this.router.navigate(['/products'], {
      queryParams: { q: null },
      queryParamsHandling: 'merge',
    });
  }

  changePage(nextPage: number): void {
    this.page.set(nextPage);
    this.loadProducts();
  }

  handleHeroAction(action: 'catalog' | 'streetwear' | 'available'): void {
    if (action === 'streetwear') {
      this.setCategory(ProductsCategory.Moletons);
    } else if (action === 'available') {
      this.setStatus(StatusProduct.Available);
    }

    this.catalogSection()?.nativeElement.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  goToSlide(index: number): void {
    const container = this.heroCarousel()?.nativeElement;
    const bounded = (index + this.heroSlides.length) % this.heroSlides.length;
    this.activeSlide.set(bounded);

    if (container) {
      container.scrollTo({
        left: bounded * container.clientWidth,
        behavior: 'smooth',
      });
    }
  }

  prevSlide(): void {
    this.goToSlide(this.activeSlide() - 1);
  }

  nextSlide(): void {
    this.goToSlide(this.activeSlide() + 1);
  }

  onHeroScroll(): void {
    const container = this.heroCarousel()?.nativeElement;
    if (!container || container.clientWidth === 0) {
      return;
    }

    const index = Math.round(container.scrollLeft / container.clientWidth);
    if (index !== this.activeSlide() && index >= 0 && index < this.heroSlides.length) {
      this.activeSlide.set(index);
    }
  }

  pauseAutoplay(): void {
    this.stopAutoplay();
  }

  resumeAutoplay(): void {
    this.startAutoplay();
  }

  buyProduct(product: ProductResponse): void {
    const availableSizes = (product.sizes ?? []).filter((s) => s.stock > 0);
    if (availableSizes.length === 1) {
      const onlySize = availableSizes[0];
      void this.router.navigate(['/orders'], {
        queryParams: {
          productId: product.id,
          productSizeId: onlySize.id,
          size: onlySize.size,
          title: product.title,
          price: product.price,
        },
      });
      return;
    }

    void this.router.navigate(['/products', product.id]);
  }

  isOwner(product: ProductResponse): boolean {
    return product.ownerId === this.sessionStore.userId();
  }

  canDelete(product: ProductResponse): boolean {
    return (
      this.isOwner(product) ||
      this.sessionStore.role() === 'Admin'
    );
  }

  deleteProduct(id: string): void {
    this.productsApi.delete(id).subscribe({
      next: () => this.loadProducts(),
      error: (err: unknown) => {
        this.errorMessage.set(extractApiErrorMessage(err, 'Não foi possível excluir o produto.'));
      },
    });
  }

  categoryLabel(category: ProductsCategory): string {
    return PRODUCTS_CATEGORY_LABELS[category] ?? 'Drop';
  }

  private startAutoplay(): void {
    if (this.autoplayTimer !== null) {
      return;
    }

    this.autoplayTimer = setInterval(() => {
      this.nextSlide();
    }, 5500);
  }

  private stopAutoplay(): void {
    if (this.autoplayTimer !== null) {
      clearInterval(this.autoplayTimer);
      this.autoplayTimer = null;
    }
  }
}
