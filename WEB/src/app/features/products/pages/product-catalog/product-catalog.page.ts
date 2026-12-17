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
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { distinctUntilChanged, finalize, map } from 'rxjs';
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
  selector: 'app-product-catalog-page',
  standalone: true,
  imports: [CurrencyPipe, ReactiveFormsModule, AnimateIconComponent],
  template: `
    <section class="space-y-8">
      <div class="relative overflow-hidden rounded-sm border border-grind bg-concrete">
        <div
          #heroCarousel
          (scroll)="onHeroScroll()"
          class="ruaz-no-scrollbar flex snap-x snap-mandatory overflow-x-auto scroll-smooth"
        >
          @for (slide of heroSlides; track slide.id; let i = $index) {
            <div class="relative min-h-[250px] w-full shrink-0 snap-center overflow-hidden bg-asphalt md:min-h-[285px]">
              <div
                class="ruaz-grid-bg pointer-events-none absolute inset-0 opacity-80"
                aria-hidden="true"
              ></div>

              <div
                class="pointer-events-none absolute inset-y-0 right-0 hidden w-[46%] flex-col items-end justify-center overflow-hidden pr-10 md:flex"
                aria-hidden="true"
              >
                <span class="ruaz-ghost-text select-none font-display text-[7.5rem] font-extrabold italic leading-[0.82] tracking-tighter">
                  {{ slide.watermark }}
                </span>
                <span class="mt-2 font-mono text-[11px] font-bold uppercase tracking-[0.35em] text-muted/70">
                  {{ slide.footerCode }}
                </span>
              </div>

              <div
                class="ruaz-hero-slash pointer-events-none absolute inset-y-0 left-0 hidden w-[60.5%] bg-white/95 md:block"
                aria-hidden="true"
              ></div>

              <div
                [class]="slide.panelClass"
                class="ruaz-hero-slash relative z-10 flex min-h-[250px] w-full flex-col justify-center overflow-hidden px-6 py-8 sm:px-10 md:min-h-[285px] md:w-[60%] md:pr-24"
              >
                <div class="ruaz-halftone pointer-events-none absolute inset-0 opacity-45" aria-hidden="true"></div>

                <div class="relative z-10">
                  <div class="relative inline-block w-fit">
                    <h1 class="ruaz-poster-shadow font-display text-6xl font-extrabold italic uppercase leading-[0.86] tracking-tight text-volt sm:text-7xl lg:text-[5.25rem]">
                      {{ slide.title }}
                    </h1>
                    <svg
                      viewBox="0 0 240 24"
                      fill="none"
                      aria-hidden="true"
                      class="-mt-1 ml-auto w-3/4 sm:w-[74%]"
                    >
                      <path
                        d="M6 15C62 7 156 5 234 9"
                        stroke="#ff3b1f"
                        stroke-width="4.5"
                        stroke-linecap="round"
                      />
                      <path
                        d="M42 20C102 15 170 13 226 16"
                        stroke="#ff3b1f"
                        stroke-width="2.5"
                        stroke-linecap="round"
                      />
                    </svg>
                  </div>

                  <p class="mt-2 font-mono text-xs font-bold italic uppercase tracking-[0.35em] text-white sm:text-sm">
                    {{ slide.subtitle }}
                  </p>

                  <div class="mt-6 flex items-center gap-3">
                    <button
                      type="button"
                      (click)="handleHeroAction(slide.action)"
                      class="group inline-flex cursor-pointer items-center justify-center gap-2 rounded-xs bg-flare px-6 py-3 font-mono text-xs font-extrabold uppercase tracking-[0.12em] text-ink shadow-[4px_4px_0_#111114] transition-all hover:translate-x-[2px] hover:translate-y-[2px] hover:shadow-[2px_2px_0_#111114] sm:text-sm"
                    >
                      @if (slide.action === 'create') {
                        <app-animate-icon [name]="showCreateForm() ? 'x' : 'plus'" [size]="16" />
                        {{ showCreateForm() ? 'Fechar formulário' : slide.ctaLabel }}
                      } @else {
                        <app-animate-icon name="arrow-right" [size]="16" />
                        {{ slide.ctaLabel }}
                      }
                    </button>
                  </div>
                </div>
              </div>
            </div>
          }
        </div>

        <div class="absolute bottom-12 right-4 z-30 flex items-center gap-2 rounded-xs border border-grind bg-asphalt/85 px-2 py-1.5 backdrop-blur-sm">
          <button
            type="button"
            (click)="prevSlide()"
            aria-label="Slide anterior"
            class="group flex h-7 w-7 cursor-pointer items-center justify-center rounded-xs text-chalk transition-colors hover:bg-slab hover:text-volt"
          >
            <app-animate-icon name="chevron-left" [size]="16" />
          </button>

          <div class="flex items-center gap-1.5 px-1">
            @for (slide of heroSlides; track slide.id; let i = $index) {
              <button
                type="button"
                (click)="goToSlide(i)"
                [attr.aria-label]="'Ir para slide ' + (i + 1)"
                [attr.aria-current]="activeSlide() === i ? 'true' : null"
                [class]="
                  activeSlide() === i
                    ? 'w-6 bg-volt'
                    : 'w-2 bg-chalk/30 hover:bg-chalk/60'
                "
                class="h-1.5 cursor-pointer rounded-full transition-all duration-300"
              ></button>
            }
          </div>

          <button
            type="button"
            (click)="nextSlide()"
            aria-label="Próximo slide"
            class="group flex h-7 w-7 cursor-pointer items-center justify-center rounded-xs text-chalk transition-colors hover:bg-slab hover:text-volt"
          >
            <app-animate-icon name="chevron-right" [size]="16" />
          </button>
        </div>

        <div class="overflow-hidden border-t border-grind bg-volt py-1.5 text-ink">
          <div class="ruaz-marquee-track font-display text-xs font-extrabold italic uppercase tracking-[0.2em]">
            <div class="flex shrink-0 items-center gap-8 pr-8">
              <span>RUAZ&reg;</span>
              <span class="opacity-45">/</span>
              <span>DIRETO DO ASFALTO</span>
              <span class="opacity-45">/</span>
              <span>CORTE PESADO</span>
              <span class="opacity-45">/</span>
              <span>SEM REPOSIÇÃO</span>
              <span class="opacity-45">/</span>
              <span>SKATE &amp; CONCRETO</span>
              <span class="opacity-45">/</span>
              <span>CULTURA DE RUA</span>
              <span class="opacity-45">/</span>
            </div>
            <div class="flex shrink-0 items-center gap-8 pr-8" aria-hidden="true">
              <span>RUAZ&reg;</span>
              <span class="opacity-45">/</span>
              <span>DIRETO DO ASFALTO</span>
              <span class="opacity-45">/</span>
              <span>CORTE PESADO</span>
              <span class="opacity-45">/</span>
              <span>SEM REPOSIÇÃO</span>
              <span class="opacity-45">/</span>
              <span>SKATE &amp; CONCRETO</span>
              <span class="opacity-45">/</span>
              <span>CULTURA DE RUA</span>
              <span class="opacity-45">/</span>
            </div>
          </div>
        </div>
      </div>

      @if (showCreateForm()) {
        <div class="border border-volt/50 bg-concrete p-6">
          <div class="mb-5 flex items-center justify-between">
            <h2 class="font-display text-xl font-bold uppercase text-chalk">Novo Produto</h2>
            <span class="font-mono text-[11px] uppercase tracking-wider text-volt">FORM-DATA // POST /API/PRODUCTS</span>
          </div>

          @if (createError()) {
            <div class="mb-4 border border-flare/60 bg-flare/10 px-4 py-3 text-sm text-flare">
              {{ createError() }}
            </div>
          }

          <form [formGroup]="createForm" (ngSubmit)="submitProduct()" class="grid gap-4 md:grid-cols-2">
            <div>
              <label for="title" class="mb-1 block font-mono text-xs uppercase tracking-wider text-muted">Título</label>
              <input
                id="title"
                type="text"
                formControlName="title"
                placeholder="Ex.: Hoodie Oversized Concrete"
                class="w-full border border-grind bg-asphalt px-3.5 py-2.5 text-sm text-chalk focus:border-volt focus:outline-none"
              />
            </div>

            <div>
              <label for="category" class="mb-1 block font-mono text-xs uppercase tracking-wider text-muted">Categoria</label>
              <select
                id="category"
                formControlName="category"
                class="w-full border border-grind bg-asphalt px-3.5 py-2.5 text-sm text-chalk focus:border-volt focus:outline-none"
              >
                <option [ngValue]="categories.Streetwear">Streetwear</option>
                <option [ngValue]="categories.Fashion">Fashion</option>
                <option [ngValue]="categories.Sportive">Sportive</option>
              </select>
            </div>

            <div>
              <label for="price" class="mb-1 block font-mono text-xs uppercase tracking-wider text-muted">Preço (R$)</label>
              <input
                id="price"
                type="number"
                step="0.01"
                formControlName="price"
                class="w-full border border-grind bg-asphalt px-3.5 py-2.5 font-mono text-sm text-chalk focus:border-volt focus:outline-none"
              />
            </div>

            <div>
              <label for="stock" class="mb-1 block font-mono text-xs uppercase tracking-wider text-muted">Estoque</label>
              <input
                id="stock"
                type="number"
                formControlName="stock"
                class="w-full border border-grind bg-asphalt px-3.5 py-2.5 font-mono text-sm text-chalk focus:border-volt focus:outline-none"
              />
            </div>

            <div class="md:col-span-2">
              <label for="description" class="mb-1 block font-mono text-xs uppercase tracking-wider text-muted">Descrição</label>
              <textarea
                id="description"
                rows="2"
                formControlName="description"
                placeholder="Detalhes do tecido, modelagem e edição..."
                class="w-full border border-grind bg-asphalt px-3.5 py-2.5 text-sm text-chalk focus:border-volt focus:outline-none"
              ></textarea>
            </div>

            <div class="flex justify-end gap-3 md:col-span-2">
              <button
                type="button"
                (click)="toggleCreateDrawer()"
                class="cursor-pointer border border-grind px-4 py-2.5 font-mono text-xs uppercase tracking-wider text-muted hover:text-chalk"
              >
                Cancelar
              </button>
              <button
                type="submit"
                [disabled]="creating()"
                class="group inline-flex cursor-pointer items-center gap-2 rounded-xs bg-volt px-5 py-2.5 font-mono text-xs font-bold uppercase tracking-wider text-ink hover:bg-volt-dim disabled:opacity-60"
              >
                @if (creating()) {
                  <app-animate-icon name="loader" [size]="15" />
                  Publicando...
                } @else {
                  <app-animate-icon name="check" [size]="15" />
                  Publicar drop
                }
              </button>
            </div>
          </form>
        </div>
      }

      <div class="flex flex-wrap items-center justify-between gap-4 border-b border-grind pb-4">
        <div class="flex flex-wrap items-center gap-2">
          <button
            type="button"
            (click)="setCategory(null)"
            [class]="selectedCategory() === null ? 'border-volt bg-volt text-ink' : 'border-grind bg-transparent text-chalk hover:border-volt/70'"
            class="cursor-pointer rounded-xs border px-4 py-1.5 font-mono text-xs font-bold uppercase tracking-wider transition-colors"
          >
            Todos
          </button>
          <button
            type="button"
            (click)="setCategory(categories.Streetwear)"
            [class]="selectedCategory() === categories.Streetwear ? 'border-volt bg-volt text-ink' : 'border-grind bg-transparent text-chalk hover:border-volt/70'"
            class="cursor-pointer rounded-xs border px-4 py-1.5 font-mono text-xs font-bold uppercase tracking-wider transition-colors"
          >
            Streetwear
          </button>
          <button
            type="button"
            (click)="setCategory(categories.Fashion)"
            [class]="selectedCategory() === categories.Fashion ? 'border-volt bg-volt text-ink' : 'border-grind bg-transparent text-chalk hover:border-volt/70'"
            class="cursor-pointer rounded-xs border px-4 py-1.5 font-mono text-xs font-bold uppercase tracking-wider transition-colors"
          >
            Fashion
          </button>
          <button
            type="button"
            (click)="setCategory(categories.Sportive)"
            [class]="selectedCategory() === categories.Sportive ? 'border-volt bg-volt text-ink' : 'border-grind bg-transparent text-chalk hover:border-volt/70'"
            class="cursor-pointer rounded-xs border px-4 py-1.5 font-mono text-xs font-bold uppercase tracking-wider transition-colors"
          >
            Sportive
          </button>
        </div>

        <div class="flex flex-wrap items-center gap-2 font-mono text-xs">
          <button
            type="button"
            (click)="setStatus(null)"
            [class]="selectedStatus() === null ? 'border-2 border-cobalt bg-cobalt/10 text-chalk' : 'border border-grind text-chalk/80 hover:border-cobalt/70 hover:text-chalk'"
            class="cursor-pointer rounded-xs px-3.5 py-1.5 font-semibold uppercase tracking-wider transition-colors"
          >
            Qualquer status
          </button>
          <button
            type="button"
            (click)="setStatus(statuses.Available)"
            [class]="selectedStatus() === statuses.Available ? 'border-2 border-cobalt bg-cobalt/10 text-chalk' : 'border border-grind text-chalk/80 hover:border-cobalt/70 hover:text-chalk'"
            class="cursor-pointer rounded-xs px-3.5 py-1.5 font-semibold uppercase tracking-wider transition-colors"
          >
            Disponíveis
          </button>
          <button
            type="button"
            (click)="setStatus(statuses.Exhausted)"
            [class]="selectedStatus() === statuses.Exhausted ? 'border-2 border-flare bg-flare/10 text-flare' : 'border border-grind text-chalk/80 hover:border-flare/70 hover:text-chalk'"
            class="cursor-pointer rounded-xs px-3.5 py-1.5 font-semibold uppercase tracking-wider transition-colors"
          >
            Esgotados
          </button>
        </div>
      </div>

      @if (errorMessage()) {
        <div class="border border-flare/60 bg-flare/10 px-4 py-3 text-sm text-flare">
          {{ errorMessage() }}
        </div>
      }

      @if (loading()) {
        <div class="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          @for (slot of [1, 2, 3, 4, 5, 6]; track slot) {
            <div class="h-72 animate-pulse border border-grind bg-concrete p-5"></div>
          }
        </div>
      } @else if (products().length === 0) {
        <div class="flex flex-col items-center justify-center border border-dashed border-grind bg-concrete/60 px-6 py-16 text-center">
          <span class="flex h-12 w-12 items-center justify-center border border-grind bg-asphalt text-muted">
            <app-animate-icon name="tag" [size]="22" />
          </span>
          <h3 class="mt-4 font-display text-lg font-bold uppercase text-chalk">Nenhum drop encontrado</h3>
          <p class="mt-1 max-w-sm text-xs text-muted">
            Ajuste os filtros ou publique o primeiro produto da coleção clicando em "Lançar novo drop".
          </p>
        </div>
      } @else {
        <div class="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          @for (product of products(); track product.id) {
            <article class="group flex flex-col justify-between border border-grind bg-concrete transition-colors hover:border-volt/70">
              <div>
                <div class="relative flex h-44 items-center justify-between overflow-hidden border-b border-grind bg-slab p-5">
                  @if (product.imageUrl) {
                    <img
                      [src]="product.imageUrl"
                      [alt]="product.title"
                      class="absolute inset-0 h-full w-full object-cover opacity-85 transition-transform duration-300 group-hover:scale-105"
                    />
                  } @else {
                    <div class="flex h-full w-full flex-col items-center justify-center border border-dashed border-grind/80 bg-asphalt/50">
                      <span class="font-display text-3xl font-extrabold tracking-widest text-grind">RUAZ</span>
                      <span class="mt-1 font-mono text-[10px] uppercase tracking-[0.25em] text-muted">DROP VISUAL</span>
                    </div>
                  }

                  <span class="absolute left-3 top-3 bg-asphalt/90 px-2.5 py-1 font-mono text-[10px] font-bold uppercase tracking-widest text-chalk">
                    {{ categoryLabel(product.category) }}
                  </span>

                  <span
                    [class]="
                      product.status === statuses.Available
                        ? 'bg-volt text-ink'
                        : 'bg-flare text-ink'
                    "
                    class="absolute right-3 top-3 px-2.5 py-1 font-mono text-[10px] font-bold uppercase tracking-widest"
                  >
                    {{ product.status === statuses.Available ? 'EM ESTOQUE' : 'ESGOTADO' }}
                  </span>
                </div>

                <div class="p-5">
                  <h3 class="font-display text-lg font-bold uppercase tracking-tight text-chalk">
                    {{ product.title }}
                  </h3>
                  <p class="mt-1.5 line-clamp-2 min-h-[2.5rem] text-xs leading-relaxed text-muted">
                    {{ product.description || 'Peça exclusiva da coleção urbana RUAZ.' }}
                  </p>
                </div>
              </div>

              <div class="border-t border-grind px-5 py-4">
                <div class="flex items-baseline justify-between">
                  <span class="font-mono text-xl font-bold text-volt">
                    {{ product.price | currency: 'BRL' : 'symbol' : '1.2-2' }}
                  </span>
                  <span class="font-mono text-xs text-muted">
                    STOCK: <strong class="text-chalk">{{ product.stock }}</strong>
                  </span>
                </div>

                <div class="mt-4 flex items-center gap-2">
                  <button
                    type="button"
                    [disabled]="product.status !== statuses.Available"
                    (click)="buyProduct(product)"
                    class="group flex flex-1 cursor-pointer items-center justify-center gap-2 rounded-xs bg-volt px-4 py-2.5 font-mono text-xs font-bold uppercase tracking-wider text-ink transition-colors hover:bg-volt-dim disabled:cursor-not-allowed disabled:bg-slab disabled:text-muted"
                  >
                    <app-animate-icon name="bag" [size]="15" />
                    {{ product.status === statuses.Available ? 'Comprar' : 'Esgotado' }}
                  </button>

                  @if (canDelete(product)) {
                    <button
                      type="button"
                      (click)="deleteProduct(product.id)"
                      title="Remover produto"
                      class="cursor-pointer border border-grind px-3 py-2.5 font-mono text-xs uppercase text-muted transition-colors hover:border-flare hover:text-flare"
                    >
                      <app-animate-icon name="x" [size]="15" />
                    </button>
                  }
                </div>
              </div>
            </article>
          }
        </div>

        @if (totalPages() > 1) {
          <div class="flex items-center justify-between border-t border-grind pt-4 font-mono text-xs">
            <span class="text-muted">PÁGINA {{ page() }} DE {{ totalPages() }}</span>
            <div class="flex gap-2">
              <button
                type="button"
                [disabled]="page() <= 1"
                (click)="changePage(page() - 1)"
                class="cursor-pointer border border-grind px-3 py-1.5 uppercase text-chalk hover:border-volt disabled:opacity-40"
              >
                Anterior
              </button>
              <button
                type="button"
                [disabled]="page() >= totalPages()"
                (click)="changePage(page() + 1)"
                class="cursor-pointer border border-grind px-3 py-1.5 uppercase text-chalk hover:border-volt disabled:opacity-40"
              >
                Próxima
              </button>
            </div>
          </div>
        }
      }
    </section>
  `,
})
export class ProductCatalogPage implements OnInit {
  private readonly productsApi = inject(ProductsApiService);
  private readonly sessionStore = inject(SessionStore);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly heroCarousel = viewChild<ElementRef<HTMLElement>>('heroCarousel');

  readonly heroSlides: ReadonlyArray<{
    id: string;
    title: string;
    subtitle: string;
    ctaLabel: string;
    action: 'create' | 'streetwear' | 'available';
    panelClass: string;
    watermark: string;
    footerCode: string;
  }> = [
    {
      id: 'drops',
      title: 'DROPS',
      subtitle: 'STREET / SKATE',
      ctaLabel: 'Lançar novo drop',
      action: 'create',
      panelClass: 'bg-gradient-to-br from-cobalt via-cobalt to-cobalt-deep',
      watermark: 'RUAZ',
      footerCode: '01 // SEM REPOSIÇÃO',
    },
    {
      id: 'capsule',
      title: 'CAPSULE',
      subtitle: 'CORTE PESADO',
      ctaLabel: 'Ver Streetwear',
      action: 'streetwear',
      panelClass: 'bg-gradient-to-br from-cobalt-deep via-cobalt to-asphalt',
      watermark: 'DROP 26',
      footerCode: '02 // STREETWEAR',
    },
    {
      id: 'pista',
      title: 'NA PISTA',
      subtitle: 'PRONTA ENTREGA',
      ctaLabel: 'Filtrar disponíveis',
      action: 'available',
      panelClass: 'bg-gradient-to-br from-asphalt via-cobalt-deep to-cobalt',
      watermark: 'SKATE',
      footerCode: '03 // DISPONÍVEIS AGORA',
    },
  ];

  readonly activeSlide = signal(0);
  readonly categories = ProductsCategory;
  readonly statuses = StatusProduct;

  readonly products = signal<ProductResponse[]>([]);
  readonly searchQuery = signal('');
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly page = signal(1);
  readonly totalPages = signal(1);
  readonly selectedCategory = signal<ProductsCategory | null>(null);
  readonly selectedStatus = signal<StatusProduct | null>(null);

  readonly showCreateForm = signal(false);
  readonly creating = signal(false);
  readonly createError = signal<string | null>(null);

  readonly createForm = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(120)]],
    description: ['', [Validators.maxLength(1000)]],
    price: [0, [Validators.required, Validators.min(0)]],
    stock: [1, [Validators.required, Validators.min(0)]],
    category: [ProductsCategory.Streetwear, [Validators.required]],
  });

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
  }

  loadProducts(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.productsApi
      .getAll({
        page: this.page(),
        pageSize: 9,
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

  changePage(nextPage: number): void {
    this.page.set(nextPage);
    this.loadProducts();
  }

  toggleCreateDrawer(): void {
    this.showCreateForm.update((open) => !open);
    this.createError.set(null);
  }

  handleHeroAction(action: 'create' | 'streetwear' | 'available'): void {
    if (action === 'create') {
      this.toggleCreateDrawer();
      return;
    }

    if (action === 'streetwear') {
      this.setCategory(ProductsCategory.Streetwear);
      return;
    }

    this.setStatus(StatusProduct.Available);
  }

  goToSlide(index: number): void {
    const container = this.heroCarousel()?.nativeElement;
    if (!container) {
      return;
    }

    const bounded = (index + this.heroSlides.length) % this.heroSlides.length;
    this.activeSlide.set(bounded);
    container.scrollTo({
      left: bounded * container.clientWidth,
      behavior: 'smooth',
    });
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

  submitProduct(): void {
    if (this.createForm.invalid) {
      this.createForm.markAllAsTouched();
      this.createError.set('Preencha título, preço e estoque válidos.');
      return;
    }

    this.creating.set(true);
    this.createError.set(null);

    this.productsApi
      .create(this.createForm.getRawValue())
      .pipe(finalize(() => this.creating.set(false)))
      .subscribe({
        next: () => {
          this.createForm.reset({
            title: '',
            description: '',
            price: 0,
            stock: 1,
            category: ProductsCategory.Streetwear,
          });
          this.showCreateForm.set(false);
          this.page.set(1);
          this.loadProducts();
        },
        error: (err: unknown) => {
          this.createError.set(extractApiErrorMessage(err, 'Não foi possível criar o produto.'));
        },
      });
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

  canDelete(product: ProductResponse): boolean {
    return (
      product.ownerId === this.sessionStore.userId() ||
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
}
