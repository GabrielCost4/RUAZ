import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PagedResult } from '../../../shared/models/paged-result.model';
import { CreateProductReportRequest } from '../models/create-product-report-request.model';
import { CreateProductRequest } from '../models/create-product-request.model';
import { ProductFilterRequest } from '../models/product-filter-request.model';
import { ProductReportResponse } from '../models/product-report-response.model';
import { ProductResponse } from '../models/product-response.model';
import { UpdateProductRequest } from '../models/update-product-request.model';

@Injectable({ providedIn: 'root' })
export class ProductsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/Products`;

  getAll(filter: ProductFilterRequest): Observable<PagedResult<ProductResponse>> {
    let params = new HttpParams();

    if (filter.page !== undefined) {
      params = params.set('page', filter.page);
    }
    if (filter.pageSize !== undefined) {
      params = params.set('pageSize', filter.pageSize);
    }
    if (filter.category !== undefined && filter.category !== null) {
      params = params.set('category', filter.category);
    }
    if (filter.status !== undefined && filter.status !== null) {
      params = params.set('status', filter.status);
    }
    if (filter.search?.trim()) {
      params = params.set('search', filter.search.trim());
    }

    return this.http.get<PagedResult<ProductResponse>>(this.baseUrl, { params });
  }

  getById(id: string): Observable<ProductResponse> {
    return this.http.get<ProductResponse>(`${this.baseUrl}/${id}`);
  }

  create(payload: CreateProductRequest): Observable<ProductResponse> {
    const formData = new FormData();
    formData.append('Title', payload.title);
    formData.append('Description', payload.description);
    formData.append('Price', String(payload.price));
    formData.append('Category', String(payload.category));

    payload.sizes.forEach((item, index) => {
      formData.append(`Sizes[${index}].Size`, item.size);
      formData.append(`Sizes[${index}].Stock`, String(item.stock));
    });

    if (payload.image) {
      formData.append('Image', payload.image);
    }

    return this.http.post<ProductResponse>(this.baseUrl, formData);
  }

  update(id: string, payload: UpdateProductRequest): Observable<ProductResponse> {
    return this.http.put<ProductResponse>(`${this.baseUrl}/${id}`, payload);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  report(productId: string, payload: CreateProductReportRequest): Observable<ProductReportResponse> {
    return this.http.post<ProductReportResponse>(`${this.baseUrl}/${productId}/report`, payload);
  }
}
