import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { SessionStore } from '../../../../core/stores/session.store';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import { TypeActivity } from '../../../../shared/enums/type-activity.enum';
import { AuthApiService } from '../../services/auth-api.service';

@Component({
  selector: 'app-register-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, AnimateIconComponent],
  template: `
    <section class="mx-auto max-w-2xl border border-grind bg-concrete p-8">
      <div class="mb-6 flex items-start justify-between gap-4">
        <div>
          <span class="font-mono text-xs uppercase tracking-[0.2em] text-volt">Novo Cadastro</span>
          <h1 class="mt-1 font-display text-3xl font-extrabold uppercase text-chalk">Junte-se ao RUAZ</h1>
        </div>
        <span class="flex h-10 w-10 items-center justify-center border border-grind bg-asphalt text-volt">
          <app-animate-icon name="shield" [size]="20" />
        </span>
      </div>

      @if (errorMessage()) {
        <div class="mb-6 border border-flare/60 bg-flare/10 px-4 py-3 text-sm text-flare">
          {{ errorMessage() }}
        </div>
      }

      <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-5">
        <div>
          <label for="name" class="mb-1.5 block font-mono text-xs font-semibold uppercase tracking-wider text-muted">
            Nome / Marca
          </label>
          <input
            id="name"
            type="text"
            formControlName="name"
            placeholder="Ex.: Gabriel Skate Shop"
            class="w-full border border-grind bg-asphalt px-4 py-3 text-sm text-chalk placeholder:text-muted/50 focus:border-volt focus:outline-none"
          />
        </div>

        <div>
          <label for="email" class="mb-1.5 block font-mono text-xs font-semibold uppercase tracking-wider text-muted">
            E-mail
          </label>
          <input
            id="email"
            type="email"
            formControlName="email"
            placeholder="voce@ruaz.dev"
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
            placeholder="Mín. 8 chars, letra, número e símbolo"
            class="w-full border border-grind bg-asphalt px-4 py-3 text-sm text-chalk placeholder:text-muted/50 focus:border-volt focus:outline-none"
          />
        </div>

        <div>
          <span class="mb-2 block font-mono text-xs font-semibold uppercase tracking-wider text-muted">
            Perfil da conta
          </span>
          <div class="grid grid-cols-2 gap-3">
            <button
              type="button"
              (click)="selectRole(typeActivity.User)"
              [class]="
                form.controls.typeActivity.value === typeActivity.User
                  ? 'border-volt bg-volt/10 text-volt'
                  : 'border-grind bg-asphalt text-muted hover:border-chalk/40'
              "
              class="cursor-pointer border p-4 text-left transition-colors"
            >
              <span class="block font-mono text-xs font-bold uppercase tracking-wider">User</span>
              <span class="mt-1 block text-xs text-muted">Comprar drops e anunciar peças</span>
            </button>

            <button
              type="button"
              (click)="selectRole(typeActivity.Store)"
              [class]="
                form.controls.typeActivity.value === typeActivity.Store
                  ? 'border-volt bg-volt/10 text-volt'
                  : 'border-grind bg-asphalt text-muted hover:border-chalk/40'
              "
              class="cursor-pointer border p-4 text-left transition-colors"
            >
              <span class="block font-mono text-xs font-bold uppercase tracking-wider">Store</span>
              <span class="mt-1 block text-xs text-muted">Loja oficial e gestão de drops</span>
            </button>
          </div>
        </div>

        <button
          type="submit"
          [disabled]="loading()"
          class="group flex w-full cursor-pointer items-center justify-center gap-2 bg-volt px-5 py-3.5 font-mono text-xs font-bold uppercase tracking-[0.18em] text-asphalt transition-colors hover:bg-volt-dim disabled:cursor-not-allowed disabled:opacity-60"
        >
          @if (loading()) {
            <app-animate-icon name="loader" [size]="16" />
            Criando conta...
          } @else {
            Criar conta e entrar
            <app-animate-icon name="arrow-right" [size]="16" />
          }
        </button>
      </form>

      <p class="mt-6 text-center text-xs text-muted">
        Já tem conta?
        <a routerLink="/auth/login" class="font-mono font-semibold uppercase text-volt hover:underline">
          Fazer login
        </a>
      </p>
    </section>
  `,
})
export class RegisterPage {
  private readonly fb = inject(FormBuilder);
  private readonly authApi = inject(AuthApiService);
  private readonly sessionStore = inject(SessionStore);
  private readonly router = inject(Router);

  readonly typeActivity = TypeActivity;
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(128)]],
    typeActivity: [TypeActivity.User, [Validators.required]],
  });

  selectRole(role: TypeActivity): void {
    this.form.controls.typeActivity.setValue(role);
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errorMessage.set('Preencha todos os campos corretamente (senha com ao menos 8 caracteres, letra, número e símbolo).');
      return;
    }

    this.loading.set(true);
    this.errorMessage.set(null);

    this.authApi
      .register(this.form.getRawValue())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (response) => {
          this.sessionStore.setSession(response);
          void this.router.navigate(['/products']);
        },
        error: (err: unknown) => {
          this.errorMessage.set(extractApiErrorMessage(err, 'Não foi possível concluir o cadastro.'));
        },
      });
  }
}
