import { CurrencyPipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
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
  selector: 'app-product-catalog-page',
  standalone: true,
  imports: [CurrencyPipe, ReactiveFormsModule, AnimateIconComponent],
  template: `
    <section class="space-y-8">
      <div class="relative overflow-hidden border border-grind bg-concrete p-6 sm:p-10">
        <div class="pointer-events-none absolute -right-20 -top-20 h-64 w-64 rounded-full bg-volt/12 blur-3xl"></div>
        <div class="pointer-events-none absolute -bottom-24 left-1/3 h-52 w-52 rounded-full bg-flare/10 blur-3xl"></div>

        <div class="relative flex flex-col justify-between gap-6 md:flex-row md:items-end">
          <div>
            <span class="inline-flex items-center gap-2 border border-volt/40 bg-volt/10 px-3 py-1 font-mono text-[11px] font-bold uppercase tracking-[0.22em] text-volt">
              <app-animate-icon name="bolt" [size]="13" />
              SEASON 26 // LIVE DROPS
            </span>
            <h1 class="mt-4 font-display text-4xl font-extrabold uppercase leading-[0.95] tracking-tight text-chalk sm:text-5xl">
              STREET &amp; <span class="text-volt">SKATE</span> CATALOG
            </h1>
            <p class="mt-3 max-w-xl text-sm text-muted">
              Peças limitadas com controle de estoque atômico. Escolha seu drop ou publique novos itens direto na pista.
            </p>
          </div>

          <button
            type="button"
            (click)="toggleCreateDrawer()"
            class="group inline-flex cursor-pointer items-center justify-center gap-2 bg-volt px-5 py-3.5 font-mono text-xs font-bold uppercase tracking-[0.18em] text-asphalt transition-colors hover:bg-volt-dim"
          >
            <app-animate-icon [name]="showCreateForm() ? 'x' : 'plus'" [size]="16" />
            {{ showCreateForm() ? 'Fechar formulário' : 'Lançar novo drop' }}
          </button>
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
                class="group inline-flex cursor-pointer items-center gap-2 bg-volt px-5 py-2.5 font-mono text-xs font-bold uppercase tracking-wider text-asphalt hover:bg-volt-dim disabled:opacity-60"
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

      <div class="flex flex-wrap items-center justify-between gap-4 border-y border-grind py-4">
        <div class="flex flex-wrap items-center gap-2">
          <button
            type="button"
            (click)="setCategory(null)"
            [class]="selectedCategory() === null ? 'bg-volt text-asphalt' : 'border border-grind bg-concrete text-muted hover:text-chalk'"
            class="cursor-pointer px-3.5 py-1.5 font-mono text-xs font-bold uppercase tracking-wider transition-colors"
          >
            Todos
          </button>
          <button
            type="button"
            (click)="setCategory(categories.Streetwear)"
            [class]="selectedCategory() === categories.Streetwear ? 'bg-volt text-asphalt' : 'border border-grind bg-concrete text-muted hover:text-chalk'"
            class="cursor-pointer px-3.5 py-1.5 font-mono text-xs font-bold uppercase tracking-wider transition-colors"
          >
            Streetwear
          </button>
          <button
            type="button"
            (click)="setCategory(categories.Fashion)"
            [class]="selectedCategory() === categories.Fashion ? 'bg-volt text-asphalt' : 'border border-grind bg-concrete text-muted hover:text-chalk'"
            class="cursor-pointer px-3.5 py-1.5 font-mono text-xs font-bold uppercase tracking-wider transition-colors"
          >
            Fashion
          </button>
          <button
            type="button"
            (click)="setCategory(categories.Sportive)"
            [class]="selectedCategory() === categories.Sportive ? 'bg-volt text-asphalt' : 'border border-grind bg-concrete text-muted hover:text-chalk'"
            class="cursor-pointer px-3.5 py-1.5 font-mono text-xs font-bold uppercase tracking-wider transition-colors"
          >
            Sportive
          </button>
        </div>

        <div class="flex items-center gap-2 font-mono text-xs">
          <button
            type="button"
            (click)="setStatus(null)"
            [class]="selectedStatus() === null ? 'border-volt text-volt' : 'border-grind text-muted hover:text-chalk'"
            class="cursor-pointer border px-3 py-1.5 uppercase"
          >
            Qualquer status
          </button>
          <button
            type="button"
            (click)="setStatus(statuses.Available)"
            [class]="selectedStatus() === statuses.Available ? 'border-volt text-volt' : 'border-grind text-muted hover:text-chalk'"
            class="cursor-pointer border px-3 py-1.5 uppercase"
          >
            Disponíveis
          </button>
          <button
            type="button"
            (click)="setStatus(statuses.Exhausted)"
            [class]="selectedStatus() === statuses.Exhausted ? 'border-flare text-flare' : 'border-grind text-muted hover:text-chalk'"
            class="cursor-pointer border px-3 py-1.5 uppercase"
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
                        ? 'bg-volt text-asphalt'
                        : 'bg-flare text-asphalt'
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
                    class="group flex flex-1 cursor-pointer items-center justify-center gap-2 bg-volt px-4 py-2.5 font-mono text-xs font-bold uppercase tracking-wider text-asphalt transition-colors hover:bg-volt-dim disabled:cursor-not-allowed disabled:bg-slab disabled:text-muted"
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

  readonly categories = ProductsCategory;
  readonly statuses = StatusProduct;

  readonly products = signal<ProductResponse[]>([]);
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
    this.loadProducts();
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
