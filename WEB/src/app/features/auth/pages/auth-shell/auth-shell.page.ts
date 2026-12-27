import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, map, startWith } from 'rxjs';

@Component({
  selector: 'app-auth-shell-page',
  standalone: true,
  imports: [RouterOutlet],
  templateUrl: './auth-shell.page.html',
  styleUrl: './auth-shell.page.scss',
})
export class AuthShellPage {
  private readonly router = inject(Router);

  readonly isRegister = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
      startWith(this.router.url),
      map((url) => url.startsWith('/auth/register'))
    ),
    { initialValue: this.router.url.startsWith('/auth/register') }
  );
}
