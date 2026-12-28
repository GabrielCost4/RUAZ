import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ProductSizeInput } from '../../../shared/models/product-size-input.model';
import { PagedResult } from '../../../shared/models/paged-result.model';
import { ProductsCategory } from '../../../shared/enums/products-category.enum';
import { UpdateProfileRequest } from '../models/update-profile-request.model';
import { UpdateProfileResponse } from '../models/update-profile-response.model';
import { UserProductItem } from '../models/user-product-item.model';
import { UserProfileResponse } from '../models/user-profile-response.model';

@Injectable({ providedIn: 'root' })
export class ProfileApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/User`;

  getProfile(): Observable<UserProfileResponse> {
    return this.http.get<UserProfileResponse>(this.baseUrl);
  }

  getMyProducts(page = 1, pageSize = 8): Observable<PagedResult<UserProductItem>> {
    const params = new HttpParams()
      .set('page', page)
      .set('pageSize', pageSize);

    return this.http.get<PagedResult<UserProductItem>>(`${this.baseUrl}/products`, { params });
  }

  updateProfile(payload: UpdateProfileRequest): Observable<UpdateProfileResponse> {
    return this.http.put<UpdateProfileResponse>(this.baseUrl, payload);
  }

  createProduct(payload: {
    title: string;
    description: string;
    price: number;
    category: ProductsCategory;
    sizes: ProductSizeInput[];
  }): Observable<UserProductItem> {
    const formData = new FormData();
    formData.append('Title', payload.title);
    formData.append('Description', payload.description);
    formData.append('Price', String(payload.price));
    formData.append('Category', String(payload.category));

    payload.sizes.forEach((item, index) => {
      formData.append(`Sizes[${index}].Size`, item.size);
      formData.append(`Sizes[${index}].Stock`, String(item.stock));
    });

    return this.http.post<UserProductItem>(`${environment.apiUrl}/Products`, formData);
  }
}
