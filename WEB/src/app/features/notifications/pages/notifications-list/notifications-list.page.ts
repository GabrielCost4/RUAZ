import { DatePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import { NotificationResponse } from '../../models/notification-response.model';
import { NotificationsApiService } from '../../services/notifications-api.service';

@Component({
  selector: 'app-notifications-list-page',
  standalone: true,
  imports: [DatePipe, RouterLink, AnimateIconComponent],
  templateUrl: './notifications-list.page.html',
  styleUrl: './notifications-list.page.scss',
})
export class NotificationsListPage implements OnInit {
  private readonly notificationsApi = inject(NotificationsApiService);

  readonly notifications = signal<NotificationResponse[]>([]);
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly onlyUnread = signal(false);

  readonly unreadCount = computed(
    () => this.notifications().filter((item) => !item.isRead).length
  );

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

  setOnlyUnread(value: boolean): void {
    if (this.onlyUnread() === value) {
      return;
    }

    this.onlyUnread.set(value);
    this.loadNotifications();
  }

  markAsRead(id: string): void {
    this.notificationsApi.markAsRead(id).subscribe({
      next: () => this.loadNotifications(),
      error: (err: unknown) => {
        this.errorMessage.set(
          extractApiErrorMessage(err, 'Não foi possível marcar a notificação como lida.')
        );
      },
    });
  }

  markAllAsRead(): void {
    this.notificationsApi.markAllAsRead().subscribe({
      next: () => this.loadNotifications(),
      error: (err: unknown) => {
        this.errorMessage.set(
          extractApiErrorMessage(err, 'Não foi possível marcar todas as notificações como lidas.')
        );
      },
    });
  }
}
