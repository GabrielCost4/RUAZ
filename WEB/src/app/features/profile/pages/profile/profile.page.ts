import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { SessionStore } from '../../../../core/stores/session.store';
import { ThemeStore } from '../../../../core/stores/theme.store';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';

type ProfileTab = 'account' | 'security' | 'preferences';

@Component({
  selector: 'app-profile-page',
  standalone: true,
  imports: [RouterLink, ReactiveFormsModule, AnimateIconComponent],
  templateUrl: './profile.page.html',
  styleUrl: './profile.page.scss',
})
export class ProfilePage {
  readonly sessionStore = inject(SessionStore);
  readonly themeStore = inject(ThemeStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);

  readonly activeTab = signal<ProfileTab>('account');
  readonly previewNotice = signal<string | null>(null);

  readonly profileForm = this.fb.nonNullable.group({
    name: [this.sessionStore.userName() ?? '', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.email]],
    bio: ['', [Validators.maxLength(240)]],
  });

  readonly passwordForm = this.fb.nonNullable.group({
    currentPassword: ['', [Validators.required]],
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required]],
  });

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

  readonly roleDescription = computed(() => {
    switch (this.sessionStore.role()) {
      case 'Admin':
        return 'Acesso administrativo: pode publicar produtos, gerenciar pedidos e moderar itens de qualquer usuário.';
      case 'Store':
        return 'Conta de loja: pode publicar produtos, acompanhar notificações de venda e realizar pedidos.';
      default:
        return 'Conta padrão: pode explorar o catálogo, publicar itens próprios, fazer pedidos e receber notificações.';
    }
  });

  setTab(tab: ProfileTab): void {
    this.activeTab.set(tab);
    this.previewNotice.set(null);
  }

  hasMinLength(): boolean {
    return this.passwordForm.controls.newPassword.value.length >= 8;
  }

  hasLetter(): boolean {
    return /[A-Za-z]/.test(this.passwordForm.controls.newPassword.value);
  }

  hasDigit(): boolean {
    return /\d/.test(this.passwordForm.controls.newPassword.value);
  }

  hasSpecial(): boolean {
    return /[^A-Za-z0-9]/.test(this.passwordForm.controls.newPassword.value);
  }

  setTheme(dark: boolean, event: MouseEvent): void {
    if (this.themeStore.isDark() === dark) {
      return;
    }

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

  submitPreview(section: 'profile' | 'password'): void {
    if (section === 'profile') {
      this.previewNotice.set(
        'Visual pronto! A atualização dos dados da conta será conectada assim que criarmos o endpoint de perfil na API.'
      );
      return;
    }

    this.previewNotice.set(
      'Visual pronto! A troca de senha será conectada assim que criarmos o endpoint de segurança na API.'
    );
  }

  logout(): void {
    this.sessionStore.clearSession();
    void this.router.navigate(['/auth/login']);
  }
}
