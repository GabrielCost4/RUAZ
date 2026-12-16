import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { SessionStore } from '../../../../core/stores/session.store';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import { AuthApiService } from '../../services/auth-api.service';

@Component({
  selector: 'app-login-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, AnimateIconComponent],
  template: `
    <section class="mx-auto grid max-w-5xl gap-8 lg:grid-cols-12">
      <div class="relative flex flex-col justify-between overflow-hidden border border-grind bg-concrete p-8 lg:col-span-5">
        <div class="pointer-events-none absolute -right-12 -top-12 h-44 w-44 rounded-full bg-volt/15 blur-3xl"></div>
        <div>
          <span class="inline-flex items-center gap-2 border border-volt/40 bg-volt/10 px-3 py-1 font-mono text-[11px] font-bold uppercase tracking-[0.2em] text-volt">
            <app-animate-icon name="bolt" [size]="13" />
            DROP ACCESS // 24H
          </span>
          <h1 class="mt-6 font-display text-4xl font-extrabold uppercase leading-[0.95] tracking-tight text-chalk">
            CONCRETE<br />
            <span class="text-volt">CULTURE.</span>
          </h1>
          <p class="mt-4 text-sm leading-relaxed text-muted">
            Entre na sua conta RUAZ para explorar drops de streetwear e skate, acompanhar seus pedidos em tempo real e receber alertas de vendas.
          </p>
        </div>

        <div class="mt-10 border-t border-grind pt-5 font-mono text-[11px] uppercase tracking-wider text-muted">
          <div class="flex items-center justify-between">
            <span>AUTH PROTOCOL</span>
            <span class="text-volt">JWT BEARER</span>
          </div>
          <div class="mt-2 flex items-center justify-between">
            <span>STOCK ENGINE</span>
            <span class="text-chalk">ATOMIC TX</span>
          </div>
        </div>
      </div>

      <div class="border border-grind bg-concrete p-8 lg:col-span-7">
        <div class="mb-6">
          <span class="font-mono text-xs uppercase tracking-[0.2em] text-muted">Acesso</span>
          <h2 class="mt-1 font-display text-2xl font-bold uppercase text-chalk">Entrar na conta</h2>
        </div>

        @if (errorMessage()) {
          <div class="mb-6 border border-flare/60 bg-flare/10 px-4 py-3 text-sm text-flare">
            {{ errorMessage() }}
          </div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-5">
          <div>
            <label for="email" class="mb-1.5 block font-mono text-xs font-semibold uppercase tracking-wider text-muted">
              E-mail
            </label>
            <input
              id="email"
              type="email"
              formControlName="email"
              placeholder="skater@ruaz.dev"
              class="w-full border border-grind bg-asphalt px-4 py-3 text-sm text-chalk placeholder:text-muted/50 focus:border-volt focus:outline-none"
            />
          </div>

          <div>
            <label for="password" class="mb-1.5 block font-mono text-xs font-semibold uppercase tracking-wider text-muted">
              Senha
            </label>
            <input
              id="password"
              type="password"
              formControlName="password"
              placeholder="••••••••"
              class="w-full border border-grind bg-asphalt px-4 py-3 text-sm text-chalk placeholder:text-muted/50 focus:border-volt focus:outline-none"
            />
          </div>

          <button
            type="submit"
            [disabled]="loading()"
            class="group flex w-full cursor-pointer items-center justify-center gap-2 bg-volt px-5 py-3.5 font-mono text-xs font-bold uppercase tracking-[0.18em] text-asphalt transition-colors hover:bg-volt-dim disabled:cursor-not-allowed disabled:opacity-60"
          >
            @if (loading()) {
              <app-animate-icon name="loader" [size]="16" />
              Entrando...
            } @else {
              Entrar no RUAZ
              <app-animate-icon name="arrow-right" [size]="16" />
            }
          </button>
        </form>

        <p class="mt-6 text-center text-xs text-muted">
          Ainda não faz parte do crew?
          <a routerLink="/auth/register" class="font-mono font-semibold uppercase text-volt hover:underline">
            Criar conta
          </a>
        </p>
      </div>
    </section>
  `,
})
export class LoginPage {
  private readonly fb = inject(FormBuilder);
  private readonly authApi = inject(AuthApiService);
  private readonly sessionStore = inject(SessionStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    password: ['', [Validators.required, Validators.maxLength(128)]],
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errorMessage.set('Informe um e-mail válido e sua senha.');
      return;
    }

    this.loading.set(true);
    this.errorMessage.set(null);

    this.authApi
      .login(this.form.getRawValue())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (response) => {
          this.sessionStore.setSession(response);
          const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') || '/products';
          void this.router.navigateByUrl(returnUrl);
        },
        error: (err: unknown) => {
          this.errorMessage.set(extractApiErrorMessage(err, 'Falha ao autenticar. Verifique suas credenciais.'));
        },
      });
  }
}
