import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PagedResult } from '../../../shared/models/paged-result.model';
import { AdminReportFilterRequest } from '../models/admin-report-filter-request.model';
import { AdminReportItem } from '../models/admin-report-item.model';

@Injectable({ providedIn: 'root' })
export class AdminReportsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/admin/reports`;

  getAll(filter: AdminReportFilterRequest): Observable<PagedResult<AdminReportItem>> {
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

    return this.http.get<PagedResult<AdminReportItem>>(this.baseUrl, { params });
  }

  dismiss(id: string): Observable<AdminReportItem> {
    return this.http.patch<AdminReportItem>(`${this.baseUrl}/${id}/dismiss`, {});
  }

  resolveAndDeleteProduct(id: string): Observable<AdminReportItem> {
    return this.http.patch<AdminReportItem>(`${this.baseUrl}/${id}/resolve-delete-product`, {});
  }
}
