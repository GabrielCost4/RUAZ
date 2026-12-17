import { Component, input } from '@angular/core';

export type AnimateIconName =
  | 'bolt'
  | 'bag'
  | 'bell'
  | 'box'
  | 'plus'
  | 'check'
  | 'x'
  | 'logout'
  | 'arrow-right'
  | 'shield'
  | 'loader'
  | 'tag'
  | 'sun'
  | 'moon'
  | 'search'
  | 'user'
  | 'chevron-down'
  | 'chevron-left'
  | 'chevron-right';

@Component({
  selector: 'app-animate-icon',
  standalone: true,
  template: `
    @switch (name()) {
      @case ('bolt') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" class="ai-pop transition-transform duration-200" aria-hidden="true">
          <path d="M13 2L4 14h7l-1 8 10-12h-7l0-8z" />
        </svg>
      }
      @case ('bag') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" class="ai-pop transition-transform duration-200" aria-hidden="true">
          <path d="M6 7h12l1 14H5L6 7z" />
          <path d="M9 7V6a3 3 0 0 1 6 0v1" />
        </svg>
      }
      @case ('bell') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" class="ai-ring transition-transform duration-200" aria-hidden="true">
          <path d="M18 8a6 6 0 0 0-12 0c0 7-3 9-3 9h18s-3-2-3-9" />
          <path d="M13.73 21a2 2 0 0 1-3.46 0" />
        </svg>
      }
      @case ('box') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" class="ai-pop transition-transform duration-200" aria-hidden="true">
          <path d="M21 8l-9-5-9 5v8l9 5 9-5V8z" />
          <path d="M3.27 6.96L12 12l8.73-5.04" />
          <path d="M12 22V12" />
        </svg>
      }
      @case ('plus') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="square" class="ai-pop transition-transform duration-200" aria-hidden="true">
          <path d="M12 5v14M5 12h14" />
        </svg>
      }
      @case ('check') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="square" class="ai-pop transition-transform duration-200" aria-hidden="true">
          <path d="M20 6L9 17l-5-5" />
        </svg>
      }
      @case ('x') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="square" class="ai-pop transition-transform duration-200" aria-hidden="true">
          <path d="M18 6L6 18M6 6l12 12" />
        </svg>
      }
      @case ('logout') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" class="ai-nudge transition-transform duration-200" aria-hidden="true">
          <path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4" />
          <path d="M16 17l5-5-5-5" />
          <path d="M21 12H9" />
        </svg>
      }
      @case ('arrow-right') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" class="ai-nudge transition-transform duration-200" aria-hidden="true">
          <path d="M5 12h14M13 5l7 7-7 7" />
        </svg>
      }
      @case ('shield') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" class="ai-pop transition-transform duration-200" aria-hidden="true">
          <path d="M12 2l8 4v6c0 5.25-3.5 9.74-8 11-4.5-1.26-8-5.75-8-11V6l8-4z" />
        </svg>
      }
      @case ('loader') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="square" class="ai-spin" aria-hidden="true">
          <path d="M12 2a10 10 0 1 0 10 10" />
        </svg>
      }
      @case ('tag') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" class="ai-pop transition-transform duration-200" aria-hidden="true">
          <path d="M20.59 13.41l-7.17 7.17a2 2 0 0 1-2.83 0L2 12V2h10l8.59 8.59a2 2 0 0 1 0 2.82z" />
          <circle cx="7" cy="7" r="1.5" fill="currentColor" />
        </svg>
      }
      @case ('sun') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" class="ai-pop transition-transform duration-300 group-hover:rotate-45" aria-hidden="true">
          <circle cx="12" cy="12" r="4" />
          <path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M4.93 19.07l1.41-1.41M17.66 6.34l1.41-1.41" />
        </svg>
      }
      @case ('moon') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" class="ai-pop transition-transform duration-300 group-hover:-rotate-12" aria-hidden="true">
          <path d="M21 12.79A9 9 0 1 1 11.21 3a7 7 0 0 0 9.79 9.79z" />
        </svg>
      }
      @case ('search') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="ai-pop transition-transform duration-200" aria-hidden="true">
          <circle cx="11" cy="11" r="7" />
          <path d="M20 20l-3.5-3.5" />
        </svg>
      }
      @case ('user') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="ai-pop transition-transform duration-200" aria-hidden="true">
          <circle cx="12" cy="8" r="4" />
          <path d="M4 20c0-3.5 3.5-6 8-6s8 2.5 8 6" />
        </svg>
      }
      @case ('chevron-down') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="transition-transform duration-200" aria-hidden="true">
          <path d="M6 9l6 6 6-6" />
        </svg>
      }
      @case ('chevron-left') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" class="transition-transform duration-200 group-hover:-translate-x-0.5" aria-hidden="true">
          <path d="M15 18l-6-6 6-6" />
        </svg>
      }
      @case ('chevron-right') {
        <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" class="transition-transform duration-200 group-hover:translate-x-0.5" aria-hidden="true">
          <path d="M9 18l6-6-6-6" />
        </svg>
      }
    }
  `,
})
export class AnimateIconComponent {
  readonly name = input.required<AnimateIconName>();
  readonly size = input<number>(18);
}
