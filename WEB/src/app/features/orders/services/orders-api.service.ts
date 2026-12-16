import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PagedResult } from '../../../shared/models/paged-result.model';
import { CreateOrderRequest } from '../models/create-order-request.model';
import { OrderFilterRequest } from '../models/order-filter-request.model';
import { OrderResponse } from '../models/order-response.model';

@Injectable({ providedIn: 'root' })
export class OrdersApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/Orders`;

  getAll(filter: OrderFilterRequest): Observable<PagedResult<OrderResponse>> {
    let params = new HttpParams();

    if (filter.page !== undefined) {
      params = params.set('page', filter.page);
    }
    if (filter.pageSize !== undefined) {
      params = params.set('pageSize', filter.pageSize);
    }
    if (filter.status !== undefined && filter.status !== null) {
      params = params.set('status', filter.status);
    }

    return this.http.get<PagedResult<OrderResponse>>(this.baseUrl, { params });
  }

  getById(id: string): Observable<OrderResponse> {
    return this.http.get<OrderResponse>(`${this.baseUrl}/${id}`);
  }

  create(payload: CreateOrderRequest): Observable<OrderResponse> {
    return this.http.post<OrderResponse>(this.baseUrl, payload);
  }

  cancel(id: string): Observable<OrderResponse> {
    return this.http.post<OrderResponse>(`${this.baseUrl}/${id}/cancel`, null);
  }
}
