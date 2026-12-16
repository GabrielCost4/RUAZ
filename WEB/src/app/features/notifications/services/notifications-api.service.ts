import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PagedResult } from '../../../shared/models/paged-result.model';
import { NotificationFilterRequest } from '../models/notification-filter-request.model';
import { NotificationResponse } from '../models/notification-response.model';

@Injectable({ providedIn: 'root' })
export class NotificationsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/Notifications`;

  getAll(filter: NotificationFilterRequest): Observable<PagedResult<NotificationResponse>> {
    let params = new HttpParams();

    if (filter.page !== undefined) {
      params = params.set('page', filter.page);
    }
    if (filter.pageSize !== undefined) {
      params = params.set('pageSize', filter.pageSize);
    }
    if (filter.onlyUnread !== undefined) {
      params = params.set('onlyUnread', filter.onlyUnread);
    }

    return this.http.get<PagedResult<NotificationResponse>>(this.baseUrl, { params });
  }

  markAsRead(id: string): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${id}/read`, null);
  }

  markAllAsRead(): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/read-all`, null);
  }
}
