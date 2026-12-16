import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import { NotificationResponse } from '../../models/notification-response.model';
import { NotificationsApiService } from '../../services/notifications-api.service';

@Component({
  selector: 'app-notifications-list-page',
  standalone: true,
  imports: [DatePipe, AnimateIconComponent],
  template: `
    <section class="space-y-6">
      <div class="flex flex-col justify-between gap-4 border border-grind bg-concrete p-6 sm:flex-row sm:items-end">
        <div>
          <span class="font-mono text-xs uppercase tracking-[0.2em] text-volt">Alertas de Venda // Worker</span>
          <h1 class="mt-1 font-display text-3xl font-extrabold uppercase text-chalk">Notificações</h1>
        </div>

        <div class="flex flex-wrap items-center gap-2">
          <button
            type="button"
            (click)="toggleOnlyUnread()"
            [class]="onlyUnread() ? 'border-volt bg-volt/10 text-volt' : 'border-grind text-muted hover:text-chalk'"
            class="cursor-pointer border px-3.5 py-2 font-mono text-xs font-semibold uppercase tracking-wider"
          >
            {{ onlyUnread() ? 'Somente não lidas' : 'Mostrar todas' }}
          </button>

          <button
            type="button"
            (click)="markAllAsRead()"
            class="group inline-flex cursor-pointer items-center gap-1.5 bg-volt px-4 py-2 font-mono text-xs font-bold uppercase tracking-wider text-asphalt hover:bg-volt-dim"
          >
            <app-animate-icon name="check" [size]="14" />
            Marcar todas como lidas
          </button>
        </div>
      </div>

      @if (errorMessage()) {
        <div class="border border-flare/60 bg-flare/10 px-4 py-3 text-sm text-flare">
          {{ errorMessage() }}
        </div>
      }

      @if (loading()) {
        <div class="space-y-3">
          @for (slot of [1, 2, 3]; track slot) {
            <div class="h-24 animate-pulse border border-grind bg-concrete"></div>
          }
        </div>
      } @else if (notifications().length === 0) {
        <div class="flex flex-col items-center justify-center border border-dashed border-grind bg-concrete/60 px-6 py-16 text-center">
          <span class="flex h-12 w-12 items-center justify-center border border-grind bg-asphalt text-muted">
            <app-animate-icon name="bell" [size]="22" />
          </span>
          <h3 class="mt-4 font-display text-lg font-bold uppercase text-chalk">Sem alertas no momento</h3>
          <p class="mt-1 max-w-sm text-xs text-muted">
            Quando alguém comprar um produto seu, o worker da fila enviará a notificação aqui automaticamente.
          </p>
        </div>
      } @else {
        <div class="space-y-3">
          @for (item of notifications(); track item.id) {
            <article
              [class]="item.isRead ? 'border-grind bg-concrete/70 opacity-75' : 'border-volt/50 bg-concrete'"
              class="flex flex-col justify-between gap-4 border p-5 sm:flex-row sm:items-center"
            >
              <div class="flex items-start gap-3.5">
                <span
                  [class]="item.isRead ? 'bg-slab text-muted' : 'bg-volt text-asphalt'"
                  class="mt-0.5 flex h-9 w-9 shrink-0 items-center justify-center"
                >
                  <app-animate-icon name="bell" [size]="16" />
                </span>

                <div>
                  <div class="flex items-center gap-2">
                    <h3 class="font-display text-sm font-bold uppercase text-chalk">{{ item.title }}</h3>
                    @if (!item.isRead) {
                      <span class="bg-flare px-1.5 py-0.5 font-mono text-[10px] font-bold uppercase text-asphalt">
                        NOVA
                      </span>
                    }
                  </div>
                  <p class="mt-1 text-sm text-muted">{{ item.message }}</p>
                  <span class="mt-2 block font-mono text-[11px] text-muted/80">
                    {{ item.createdAt | date: 'dd/MM/yyyy HH:mm' }}
                  </span>
                </div>
              </div>

              @if (!item.isRead) {
                <button
                  type="button"
                  (click)="markAsRead(item.id)"
                  class="shrink-0 cursor-pointer border border-volt/50 px-3.5 py-2 font-mono text-[11px] font-bold uppercase tracking-wider text-volt transition-colors hover:bg-volt hover:text-asphalt"
                >
                  Marcar como lida
                </button>
              }
            </article>
          }
        </div>
      }
    </section>
  `,
})
export class NotificationsListPage implements OnInit {
  private readonly notificationsApi = inject(NotificationsApiService);

  readonly notifications = signal<NotificationResponse[]>([]);
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly onlyUnread = signal(false);

  ngOnInit(): void {
    this.loadNotifications();
  }

  loadNotifications(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.notificationsApi
      .getAll({ page: 1, pageSize: 20, onlyUnread: this.onlyUnread() })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => this.notifications.set(result.items),
        error: (err: unknown) => {
          this.errorMessage.set(extractApiErrorMessage(err, 'Erro ao carregar notificações.'));
        },
      });
  }

  toggleOnlyUnread(): void {
    this.onlyUnread.update((value) => !value);
    this.loadNotifications();
  }

  markAsRead(id: string): void {
    this.notificationsApi.markAsRead(id).subscribe({
      next: () => this.loadNotifications(),
      error: (err: unknown) => {
        this.errorMessage.set(extractApiErrorMessage(err, 'Não foi possível marcar a notificação como lida.'));
      },
    });
  }

  markAllAsRead(): void {
    this.notificationsApi.markAllAsRead().subscribe({
      next: () => this.loadNotifications(),
      error: (err: unknown) => {
        this.errorMessage.set(extractApiErrorMessage(err, 'Não foi possível marcar todas as notificações como lidas.'));
      },
    });
  }
}
