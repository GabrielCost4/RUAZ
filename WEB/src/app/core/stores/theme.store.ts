import { Injectable, computed, signal } from '@angular/core';

export type ThemeMode = 'dark' | 'light';

export interface ThemeTransitionOrigin {
  x: number;
  y: number;
}

const THEME_STORAGE_KEY = 'ruaz_theme';

interface ViewTransitionLike {
  ready: Promise<void>;
}

type DocumentWithViewTransition = Document & {
  startViewTransition?: (callback: () => void) => ViewTransitionLike;
};

@Injectable({
  providedIn: 'root',
})
export class ThemeStore {
  private readonly themeSignal = signal<ThemeMode>(this.readStoredTheme());

  readonly theme = this.themeSignal.asReadonly();
  readonly isDark = computed(() => this.themeSignal() === 'dark');

  constructor() {
    this.applyThemeToDocument(this.themeSignal());
  }

  toggleTheme(origin?: ThemeTransitionOrigin): void {
    const nextTheme: ThemeMode = this.themeSignal() === 'dark' ? 'light' : 'dark';
    this.setTheme(nextTheme, origin);
  }

  setTheme(nextTheme: ThemeMode, origin?: ThemeTransitionOrigin): void {
    if (nextTheme === this.themeSignal()) {
      return;
    }

    const x = origin?.x ?? window.innerWidth - 32;
    const y = origin?.y ?? 28;
    const endRadius = Math.hypot(
      Math.max(x, window.innerWidth - x),
      Math.max(y, window.innerHeight - y)
    );

    const prefersReducedMotion =
      typeof window !== 'undefined' &&
      window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    const doc = document as DocumentWithViewTransition;

    if (!prefersReducedMotion && typeof doc.startViewTransition === 'function') {
      const transition = doc.startViewTransition(() => {
        this.commitTheme(nextTheme);
      });

      void transition.ready.then(() => {
        document.documentElement.animate(
          {
            clipPath: [
              `circle(0px at ${x}px ${y}px)`,
              `circle(${endRadius}px at ${x}px ${y}px)`,
            ],
          },
          {
            duration: 550,
            easing: 'cubic-bezier(0.22, 1, 0.36, 1)',
            pseudoElement: '::view-transition-new(root)',
          }
        );
      });
      return;
    }

    if (!prefersReducedMotion) {
      this.playFallbackExpansion(nextTheme, x, y, endRadius);
    }

    this.commitTheme(nextTheme);
  }

  private commitTheme(theme: ThemeMode): void {
    this.themeSignal.set(theme);
    this.applyThemeToDocument(theme);
    this.persistTheme(theme);
  }

  private applyThemeToDocument(theme: ThemeMode): void {
    if (typeof document === 'undefined') {
      return;
    }

    const root = document.documentElement;
    root.classList.toggle('dark', theme === 'dark');
    root.classList.toggle('light', theme === 'light');
    root.dataset['theme'] = theme;
    root.style.colorScheme = theme;
  }

  private playFallbackExpansion(theme: ThemeMode, x: number, y: number, endRadius: number): void {
    if (typeof document === 'undefined') {
      return;
    }

    const overlay = document.createElement('div');
    overlay.style.position = 'fixed';
    overlay.style.inset = '0';
    overlay.style.pointerEvents = 'none';
    overlay.style.zIndex = '9999';
    overlay.style.backgroundColor = theme === 'dark' ? '#0b0b0d' : '#f4f4ef';
    document.body.appendChild(overlay);

    const animation = overlay.animate(
      [
        { clipPath: `circle(0px at ${x}px ${y}px)`, opacity: 0.9 },
        { clipPath: `circle(${endRadius}px at ${x}px ${y}px)`, opacity: 0 },
      ],
      {
        duration: 550,
        easing: 'cubic-bezier(0.22, 1, 0.36, 1)',
      }
    );

    animation.onfinish = () => overlay.remove();
  }

  private readStoredTheme(): ThemeMode {
    if (typeof localStorage === 'undefined') {
      return 'dark';
    }

    const stored = localStorage.getItem(THEME_STORAGE_KEY);
    return stored === 'light' ? 'light' : 'dark';
  }

  private persistTheme(theme: ThemeMode): void {
    if (typeof localStorage === 'undefined') {
      return;
    }

    localStorage.setItem(THEME_STORAGE_KEY, theme);
  }
}
