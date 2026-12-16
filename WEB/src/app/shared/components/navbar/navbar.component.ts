import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { SessionStore } from '../../../core/stores/session.store';
import { AnimateIconComponent } from '../animate-icon/animate-icon.component';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, AnimateIconComponent],
  template: `
    <header class="sticky top-0 z-40 border-b border-grind bg-asphalt/90 backdrop-blur-md">
      <div class="mx-auto flex max-w-7xl items-center justify-between px-4 py-3 sm:px-6 lg:px-8">
        <a routerLink="/products" class="group flex items-center gap-2.5">
          <span class="flex h-9 w-9 items-center justify-center bg-volt text-asphalt font-black transition-transform group-hover:-rotate-6">
            <app-animate-icon name="bolt" [size]="20" />
          </span>
          <div class="leading-none">
            <span class="block font-display text-xl font-extrabold tracking-tight text-chalk">RUAZ</span>
            <span class="block font-mono text-[10px] uppercase tracking-[0.25em] text-muted">STREET // SKATE</span>
          </div>
        </a>

        @if (sessionStore.isAuthenticated()) {
          <nav class="hidden items-center gap-1 md:flex">
            <a
              routerLink="/products"
              routerLinkActive="bg-volt text-asphalt"
              class="group flex items-center gap-2 px-3.5 py-2 font-mono text-xs font-semibold uppercase tracking-wider text-chalk transition-colors hover:bg-slab"
            >
              <app-animate-icon name="tag" [size]="15" />
              Drops
            </a>
            <a
              routerLink="/orders"
              routerLinkActive="bg-volt text-asphalt"
              class="group flex items-center gap-2 px-3.5 py-2 font-mono text-xs font-semibold uppercase tracking-wider text-chalk transition-colors hover:bg-slab"
            >
              <app-animate-icon name="box" [size]="15" />
              Pedidos
            </a>
            <a
              routerLink="/notifications"
              routerLinkActive="bg-volt text-asphalt"
              class="group flex items-center gap-2 px-3.5 py-2 font-mono text-xs font-semibold uppercase tracking-wider text-chalk transition-colors hover:bg-slab"
            >
              <app-animate-icon name="bell" [size]="15" />
              Notificações
            </a>
          </nav>

          <div class="flex items-center gap-3">
            <div class="hidden items-center gap-2 border border-grind bg-concrete px-3 py-1.5 sm:flex">
              <span class="h-2 w-2 rounded-full bg-volt"></span>
              <span class="max-w-[130px] truncate text-xs font-medium text-chalk">{{ sessionStore.userName() }}</span>
              <span class="bg-slab px-1.5 py-0.5 font-mono text-[10px] uppercase tracking-wider text-volt">
                {{ sessionStore.role() }}
              </span>
            </div>

            <button
              type="button"
              (click)="logout()"
              class="group flex cursor-pointer items-center gap-1.5 border border-grind bg-concrete px-3 py-2 font-mono text-xs font-semibold uppercase tracking-wider text-muted transition-colors hover:border-flare hover:text-flare"
            >
              <app-animate-icon name="logout" [size]="15" />
              <span class="hidden sm:inline">Sair</span>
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
              class="group flex items-center gap-1.5 bg-volt px-4 py-2 font-mono text-xs font-bold uppercase tracking-wider text-asphalt transition-colors hover:bg-volt-dim"
            >
              Criar conta
              <app-animate-icon name="arrow-right" [size]="14" />
            </a>
          </div>
        }
      </div>

      @if (sessionStore.isAuthenticated()) {
        <nav class="flex border-t border-grind bg-concrete md:hidden">
          <a
            routerLink="/products"
            routerLinkActive="text-volt border-b-2 border-volt"
            class="flex flex-1 items-center justify-center gap-1.5 py-2.5 font-mono text-[11px] font-semibold uppercase tracking-wider text-muted"
          >
            <app-animate-icon name="tag" [size]="14" />
            Drops
          </a>
          <a
            routerLink="/orders"
            routerLinkActive="text-volt border-b-2 border-volt"
            class="flex flex-1 items-center justify-center gap-1.5 py-2.5 font-mono text-[11px] font-semibold uppercase tracking-wider text-muted"
          >
            <app-animate-icon name="box" [size]="14" />
            Pedidos
          </a>
          <a
            routerLink="/notifications"
            routerLinkActive="text-volt border-b-2 border-volt"
            class="flex flex-1 items-center justify-center gap-1.5 py-2.5 font-mono text-[11px] font-semibold uppercase tracking-wider text-muted"
          >
            <app-animate-icon name="bell" [size]="14" />
            Alertas
          </a>
        </nav>
      }
    </header>
  `,
})
export class NavbarComponent {
  readonly sessionStore = inject(SessionStore);
  private readonly router = inject(Router);

  logout(): void {
    this.sessionStore.clearSession();
    void this.router.navigate(['/auth/login']);
  }
}
