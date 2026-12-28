import { CurrencyPipe } from '@angular/common';
import { Component, computed, HostListener, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { SessionStore } from '../../../../core/stores/session.store';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import {
  PRODUCTS_CATEGORY_LABELS,
  PRODUCTS_CATEGORY_OPTIONS,
  PRODUCTS_CATEGORY_SIZES,
  ProductsCategory,
} from '../../../../shared/enums/products-category.enum';
import { StatusProduct } from '../../../../shared/enums/status-product.enum';
import { ProductSizeInput } from '../../../../shared/models/product-size-input.model';
import { UserProductItem } from '../../models/user-product-item.model';
import { UserProfileResponse } from '../../models/user-profile-response.model';
import { ProfileApiService } from '../../services/profile-api.service';

@Component({
  selector: 'app-profile-page',
  standalone: true,
  imports: [CurrencyPipe, ReactiveFormsModule, RouterLink, AnimateIconComponent],
  templateUrl: './profile.page.html',
  styleUrl: './profile.page.scss',
})
export class ProfilePage implements OnInit {
  readonly sessionStore = inject(SessionStore);
  private readonly profileApi = inject(ProfileApiService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);

  readonly statuses = StatusProduct;
  readonly categoryOptions = PRODUCTS_CATEGORY_OPTIONS;

  readonly profile = signal<UserProfileResponse>({
    name: this.sessionStore.userName() ?? '',
    email: '',
    bio: '',
  });
  readonly products = signal<UserProductItem[]>([]);
  readonly productsPage = signal(1);
  readonly productsTotalPages = signal(1);
  readonly productsTotalCount = signal(0);
  readonly loadingProfile = signal(false);
  readonly loadingProducts = signal(false);
  readonly savingProfile = signal(false);
  readonly editModalOpen = signal(false);
  readonly createModalOpen = signal(false);
  readonly creatingProduct = signal(false);
  readonly createModalError = signal<string | null>(null);
  readonly selectedCategorySizes = signal<Array<{ size: string; selected: boolean; stock: number }>>([]);
  readonly successMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly productsErrorMessage = signal<string | null>(null);
  readonly modalErrorMessage = signal<string | null>(null);

  readonly profileForm = this.fb.nonNullable.group({
    name: [this.sessionStore.userName() ?? '', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.email]],
    bio: ['', [Validators.maxLength(299)]],
  });

  readonly createProductForm = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(120)]],
    description: ['', [Validators.maxLength(1000)]],
    price: [0, [Validators.required, Validators.min(0)]],
    category: [ProductsCategory.Camisetas, [Validators.required]],
  });

  readonly userInitials = computed(() => {
    const name = (this.profile().name || this.sessionStore.userName() || '').trim();
    if (!name) {
      return 'RZ';
    }

    const parts = name.split(/\s+/).filter(Boolean);
    if (parts.length === 1) {
      return parts[0].slice(0, 2).toUpperCase();
    }

    return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase();
  });

  readonly shortUserId = computed(() => {
    const id = this.sessionStore.userId();
    return id ? id.slice(0, 8).toUpperCase() : '';
  });

  readonly roleLabel = computed(() => {
    switch (this.sessionStore.role()) {
      case 'Admin':
        return 'Admin';
      case 'Store':
        return 'Loja';
      default:
        return 'Comprador';
    }
  });

  ngOnInit(): void {
    this.loadProfile();
    this.loadMyProducts();
  }

  @HostListener('document:keydown.escape')
  onEscapeKey(): void {
    if (this.editModalOpen() && !this.savingProfile()) {
      this.closeEditModal();
    }
    if (this.createModalOpen() && !this.creatingProduct()) {
      this.closeCreateModal();
    }
  }

  openCreateModal(): void {
    this.createProductForm.reset({
      title: '',
      description: '',
      price: 0,
      category: ProductsCategory.Camisetas,
    });
    this.syncSizesForCategory(ProductsCategory.Camisetas);
    this.createModalError.set(null);
    this.createModalOpen.set(true);
  }

  closeCreateModal(): void {
    if (this.creatingProduct()) {
      return;
    }

    this.createModalOpen.set(false);
    this.createModalError.set(null);
  }

  onCreateCategoryChange(category: ProductsCategory): void {
    this.syncSizesForCategory(Number(category) as ProductsCategory);
  }

  toggleCreateSize(size: string): void {
    this.selectedCategorySizes.update((list) =>
      list.map((entry) =>
        entry.size === size
          ? { ...entry, selected: !entry.selected, stock: !entry.selected && entry.stock === 0 ? 1 : entry.stock }
          : entry
      )
    );
  }

  updateCreateSizeStock(size: string, event: Event): void {
    const value = Math.max(0, Number((event.target as HTMLInputElement).value) || 0);
    this.selectedCategorySizes.update((list) =>
      list.map((entry) => (entry.size === size ? { ...entry, stock: value } : entry))
    );
  }

  submitCreateProduct(): void {
    if (this.createProductForm.invalid || this.creatingProduct()) {
      this.createProductForm.markAllAsTouched();
      return;
    }

    const chosenSizes: ProductSizeInput[] = this.selectedCategorySizes()
      .filter((entry) => entry.selected)
      .map((entry) => ({ size: entry.size, stock: entry.stock }));

    if (chosenSizes.length === 0) {
      this.createModalError.set('Selecione ao menos um tamanho da grade para o produto.');
      return;
    }

    const raw = this.createProductForm.getRawValue();
    this.creatingProduct.set(true);
    this.createModalError.set(null);

    this.profileApi
      .createProduct({
        title: raw.title.trim(),
        description: raw.description.trim(),
        price: Number(raw.price),
        category: Number(raw.category) as ProductsCategory,
        sizes: chosenSizes,
      })
      .pipe(finalize(() => this.creatingProduct.set(false)))
      .subscribe({
        next: () => {
          this.createModalOpen.set(false);
          this.productsPage.set(1);
          this.successMessage.set('Produto publicado com sucesso!');
          this.loadMyProducts();
        },
        error: (err: unknown) => {
          this.createModalError.set(
            extractApiErrorMessage(err, 'Não foi possível cadastrar o produto.')
          );
        },
      });
  }

  private syncSizesForCategory(category: ProductsCategory): void {
    const allowed = PRODUCTS_CATEGORY_SIZES[category] ?? [];
    this.selectedCategorySizes.set(
      allowed.map((size, index) => ({
        size,
        selected: allowed.length === 1 || index === 2,
        stock: allowed.length === 1 || index === 2 ? 1 : 0,
      }))
    );
  }

  openEditModal(): void {
    const current = this.profile();
    this.profileForm.reset({
      name: current.name,
      email: current.email,
      bio: current.bio,
    });
    this.modalErrorMessage.set(null);
    this.successMessage.set(null);
    this.editModalOpen.set(true);
  }

  closeEditModal(): void {
    if (this.savingProfile()) {
      return;
    }

    this.editModalOpen.set(false);
    this.modalErrorMessage.set(null);
  }

  changeProductsPage(nextPage: number): void {
    if (nextPage < 1 || nextPage > this.productsTotalPages() || nextPage === this.productsPage()) {
      return;
    }

    this.productsPage.set(nextPage);
    this.loadMyProducts();
  }

  private loadProfile(): void {
    this.loadingProfile.set(true);
    this.errorMessage.set(null);

    this.profileApi
      .getProfile()
      .pipe(finalize(() => this.loadingProfile.set(false)))
      .subscribe({
        next: (loaded) => {
          const normalized: UserProfileResponse = {
            name: loaded.name ?? '',
            email: loaded.email ?? '',
            bio: loaded.bio ?? '',
          };

          this.profile.set(normalized);
          this.profileForm.patchValue(normalized);

          if (normalized.name) {
            this.sessionStore.updateUserName(normalized.name);
          }
        },
        error: (err: unknown) => {
          this.errorMessage.set(
            extractApiErrorMessage(err, 'Não foi possível carregar os dados do perfil.')
          );
        },
      });
  }

  private loadMyProducts(): void {
    this.loadingProducts.set(true);
    this.productsErrorMessage.set(null);

    this.profileApi
      .getMyProducts(this.productsPage(), 8)
      .pipe(finalize(() => this.loadingProducts.set(false)))
      .subscribe({
        next: (result) => {
          this.products.set(result.items ?? []);
          this.productsTotalCount.set(result.totalCount ?? 0);
          this.productsTotalPages.set(Math.max(1, result.totalPages ?? 1));
        },
        error: (err: unknown) => {
          this.productsErrorMessage.set(
            extractApiErrorMessage(err, 'Não foi possível carregar seus produtos.')
          );
        },
      });
  }

  saveProfile(): void {
    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }

    const raw = this.profileForm.getRawValue();
    const name = raw.name.trim();
    const email = raw.email.trim();
    const bio = raw.bio.trim();

    this.savingProfile.set(true);
    this.modalErrorMessage.set(null);
    this.successMessage.set(null);

    this.profileApi
      .updateProfile({
        name: name || null,
        email: email || null,
        bio: bio || null,
      })
      .pipe(finalize(() => this.savingProfile.set(false)))
      .subscribe({
        next: (response) => {
          const updated: UserProfileResponse = {
            name: response.newName ?? name,
            email: response.newEmail ?? email,
            bio: response.newBio ?? bio,
          };

          this.profile.set(updated);
          this.profileForm.patchValue(updated);

          if (updated.name) {
            this.sessionStore.updateUserName(updated.name);
          }

          this.editModalOpen.set(false);
          this.successMessage.set('Perfil atualizado com sucesso!');
        },
        error: (err: unknown) => {
          this.modalErrorMessage.set(
            extractApiErrorMessage(err, 'Não foi possível atualizar os dados da conta.')
          );
        },
      });
  }

  categoryLabel(category: ProductsCategory): string {
    return PRODUCTS_CATEGORY_LABELS[category] ?? 'Produto';
  }

  logout(): void {
    this.sessionStore.clearSession();
    void this.router.navigate(['/auth/login']);
  }
}
