import { Component, computed, ElementRef, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { SessionStore } from '../../../core/stores/session.store';
import { ThemeStore } from '../../../core/stores/theme.store';
import { AnimateIconComponent } from '../animate-icon/animate-icon.component';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, AnimateIconComponent],
  host: {
    '(document:click)': 'onDocumentClick($event)',
    '(document:keydown.escape)': 'closeMenu()',
  },
  template: `
    <header class="sticky top-0 z-40 border-b border-grind/80 bg-asphalt/95 backdrop-blur-md">
      <div class="mx-auto flex max-w-7xl items-center justify-between gap-3 px-4 py-3 sm:gap-6 sm:px-6 lg:px-8">
        <a routerLink="/products" class="group flex shrink-0 items-center gap-2.5">
          <span class="flex h-8 w-8 items-center justify-center rounded-xs bg-volt text-ink transition-transform group-hover:-rotate-6">
            <app-animate-icon name="bolt" [size]="18" />
          </span>
          <span class="flex items-start font-display text-2xl font-extrabold tracking-tight text-chalk">
            RUAZ
            <sup class="ml-0.5 mt-1 font-sans text-[10px] font-semibold text-chalk/80">&reg;</sup>
          </span>
        </a>

        @if (sessionStore.isAuthenticated()) {
          <form
            (submit)="submitSearch($event)"
            class="relative hidden max-w-md flex-1 md:block lg:max-w-lg"
          >
            <button
              type="submit"
              aria-label="Pesquisar drops"
              class="absolute left-3 top-1/2 -translate-y-1/2 cursor-pointer text-muted transition-colors hover:text-volt"
            >
              <app-animate-icon name="search" [size]="16" />
            </button>
            <input
              type="search"
              [value]="searchQuery()"
              (input)="onSearchInput($event)"
              placeholder="Pesquisar drops..."
              aria-label="Pesquisar drops"
              class="w-full rounded-md border border-grind bg-concrete/80 py-2 pl-10 pr-4 text-sm text-chalk placeholder:text-muted transition-colors focus:border-volt focus:outline-none"
            />
          </form>

          <div class="flex shrink-0 items-center gap-2 sm:gap-3">
            <div class="relative">
              <button
                type="button"
                (click)="toggleProfileMenu()"
                [attr.aria-expanded]="profileMenuOpen()"
                aria-haspopup="menu"
                aria-label="Menu do usuário"
                class="group flex cursor-pointer items-center gap-1.5 rounded-full p-0.5 text-chalk transition-colors hover:text-volt"
              >
                <span class="flex h-9 w-9 items-center justify-center rounded-full border border-grind bg-slab font-mono text-xs font-bold uppercase text-chalk transition-colors group-hover:border-volt">
                  {{ userInitials() }}
                </span>
                <span [class.rotate-180]="profileMenuOpen()" class="inline-flex text-muted transition-transform duration-200 group-hover:text-chalk">
                  <app-animate-icon name="chevron-down" [size]="16" />
                </span>
              </button>

              @if (profileMenuOpen()) {
                <div
                  role="menu"
                  class="absolute right-0 mt-2.5 w-52 overflow-hidden rounded-md border border-grind bg-concrete shadow-2xl"
                >
                  @if (showProfileDetails()) {
                    <div class="border-b border-grind bg-slab/60 px-4 py-3">
                      <p class="truncate text-sm font-semibold text-chalk">{{ sessionStore.userName() }}</p>
                      <span class="mt-1 inline-block rounded-xs bg-volt/15 px-2 py-0.5 font-mono text-[10px] font-bold uppercase tracking-wider text-volt">
                        {{ sessionStore.role() }}
                      </span>
                    </div>
                  }

                  <div class="py-1.5">
                    <button
                      type="button"
                      role="menuitem"
                      (click)="toggleProfileDetails()"
                      class="group flex w-full cursor-pointer items-center gap-3 px-4 py-2.5 text-left text-sm font-medium text-chalk transition-colors hover:bg-slab"
                    >
                      <app-animate-icon name="user" [size]="16" />
                      <span>Ver perfil</span>
                    </button>

                    <a
                      routerLink="/orders"
                      role="menuitem"
                      (click)="closeMenu()"
                      class="group flex w-full items-center gap-3 px-4 py-2.5 text-sm font-medium text-chalk transition-colors hover:bg-slab"
                    >
                      <app-animate-icon name="box" [size]="16" />
                      <span>Meus pedidos</span>
                    </a>

                    <button
                      type="button"
                      role="menuitem"
                      (click)="logout()"
                      class="group flex w-full cursor-pointer items-center gap-3 px-4 py-2.5 text-left text-sm font-medium text-chalk transition-colors hover:bg-slab hover:text-flare"
                    >
                      <app-animate-icon name="logout" [size]="16" />
                      <span>Sair</span>
                    </button>
                  </div>
                </div>
              }
            </div>

            <a
              routerLink="/notifications"
              routerLinkActive="text-volt border-volt/60"
              aria-label="Notificações"
              title="Notificações"
              class="group flex h-9 w-9 items-center justify-center rounded-md border border-transparent text-chalk transition-colors hover:border-grind hover:bg-concrete hover:text-volt"
            >
              <app-animate-icon name="bell" [size]="19" />
            </a>

            <button
              type="button"
              (click)="toggleTheme($event)"
              [attr.aria-label]="themeStore.isDark() ? 'Ativar tema claro' : 'Ativar tema escuro'"
              [title]="themeStore.isDark() ? 'Ativar tema claro' : 'Ativar tema escuro'"
              class="group flex h-9 w-9 cursor-pointer items-center justify-center rounded-md border border-grind bg-concrete text-chalk transition-colors hover:border-volt hover:text-volt"
            >
              <app-animate-icon [name]="themeStore.isDark() ? 'sun' : 'moon'" [size]="16" />
            </button>
          </div>
        } @else {
          <div class="flex items-center gap-2">
            <a
              routerLink="/auth/login"
              class="px-4 py-2 font-mono text-xs font-semibold uppercase tracking-wider text-chalk transition-colors hover:text-volt"
            >
              Entrar
            </a>
            <a
              routerLink="/auth/register"
              class="group flex items-center gap-1.5 rounded-xs bg-volt px-4 py-2 font-mono text-xs font-bold uppercase tracking-wider text-ink transition-colors hover:bg-volt-dim"
            >
              Criar conta
              <app-animate-icon name="arrow-right" [size]="14" />
            </a>
            <button
              type="button"
              (click)="toggleTheme($event)"
              [attr.aria-label]="themeStore.isDark() ? 'Ativar tema claro' : 'Ativar tema escuro'"
              [title]="themeStore.isDark() ? 'Ativar tema claro' : 'Ativar tema escuro'"
              class="group flex h-9 w-9 cursor-pointer items-center justify-center rounded-md border border-grind bg-concrete text-chalk transition-colors hover:border-volt hover:text-volt"
            >
              <app-animate-icon [name]="themeStore.isDark() ? 'sun' : 'moon'" [size]="16" />
            </button>
          </div>
        }
      </div>

      @if (sessionStore.isAuthenticated()) {
        <div class="border-t border-grind/60 px-4 py-2 md:hidden">
          <form (submit)="submitSearch($event)" class="relative">
            <button
              type="submit"
              aria-label="Pesquisar drops"
              class="absolute left-3 top-1/2 -translate-y-1/2 cursor-pointer text-muted transition-colors hover:text-volt"
            >
              <app-animate-icon name="search" [size]="15" />
            </button>
            <input
              type="search"
              [value]="searchQuery()"
              (input)="onSearchInput($event)"
              placeholder="Pesquisar drops..."
              aria-label="Pesquisar drops"
              class="w-full rounded-md border border-grind bg-concrete/80 py-1.5 pl-9 pr-3 text-sm text-chalk placeholder:text-muted focus:border-volt focus:outline-none"
            />
          </form>
        </div>
      }
    </header>
  `,
})
export class NavbarComponent {
  readonly sessionStore = inject(SessionStore);
  readonly themeStore = inject(ThemeStore);
  private readonly router = inject(Router);
  private readonly elementRef = inject(ElementRef<HTMLElement>);

  readonly profileMenuOpen = signal(false);
  readonly showProfileDetails = signal(false);
  readonly searchQuery = signal('');

  readonly userInitials = computed(() => {
    const name = (this.sessionStore.userName() ?? '').trim();
    if (!name) {
      return 'RZ';
    }

    const parts = name.split(/\s+/).filter(Boolean);
    if (parts.length === 1) {
      return parts[0].slice(0, 2).toUpperCase();
    }

    return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase();
  });

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchQuery.set(value);
  }

  submitSearch(event: Event): void {
    event.preventDefault();
    this.navigateWithSearch(this.searchQuery());
  }

  toggleProfileMenu(): void {
    this.profileMenuOpen.update((open) => !open);
    if (!this.profileMenuOpen()) {
      this.showProfileDetails.set(false);
    }
  }

  toggleProfileDetails(): void {
    this.showProfileDetails.update((open) => !open);
  }

  closeMenu(): void {
    this.profileMenuOpen.set(false);
    this.showProfileDetails.set(false);
  }

  onDocumentClick(event: MouseEvent): void {
    if (!this.profileMenuOpen()) {
      return;
    }

    const target = event.target as Node | null;
    if (target && !this.elementRef.nativeElement.contains(target)) {
      this.closeMenu();
    }
  }

  toggleTheme(event: MouseEvent): void {
    const target = event.currentTarget as HTMLElement | null;
    if (target) {
      const rect = target.getBoundingClientRect();
      this.themeStore.toggleTheme({
        x: rect.left + rect.width / 2,
        y: rect.top + rect.height / 2,
      });
      return;
    }

    this.themeStore.toggleTheme({ x: event.clientX, y: event.clientY });
  }

  logout(): void {
    this.closeMenu();
    this.sessionStore.clearSession();
    void this.router.navigate(['/auth/login']);
  }

  private navigateWithSearch(query: string): void {
    const trimmed = query.trim();
    void this.router.navigate(['/products'], {
      queryParams: { q: trimmed || null },
      queryParamsHandling: 'merge',
    });
  }
}
