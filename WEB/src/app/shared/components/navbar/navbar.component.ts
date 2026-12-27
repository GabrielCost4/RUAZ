import { Component, computed, ElementRef, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { SessionStore } from '../../../core/stores/session.store';
import { ThemeStore } from '../../../core/stores/theme.store';
import { AnimateIconComponent } from '../animate-icon/animate-icon.component';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, AnimateIconComponent],
  templateUrl: './navbar.component.html',
  styleUrl: './navbar.component.scss',
  host: {
    '(document:click)': 'onDocumentClick($event)',
    '(document:keydown.escape)': 'closeMenu()',
  },
})
export class NavbarComponent {
  readonly sessionStore = inject(SessionStore);
  readonly themeStore = inject(ThemeStore);
  private readonly router = inject(Router);
  private readonly elementRef = inject(ElementRef<HTMLElement>);

  readonly profileMenuOpen = signal(false);
  readonly searchOpen = signal(false);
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

  toggleSearch(): void {
    this.searchOpen.update((open) => !open);
  }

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
  }

  closeMenu(): void {
    this.profileMenuOpen.set(false);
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
