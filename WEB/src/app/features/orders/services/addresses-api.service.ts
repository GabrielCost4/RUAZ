import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { CepAddressResponse } from '../models/cep-address-response.model';

@Injectable({ providedIn: 'root' })
export class AddressesApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/Addresses`;

  lookupCep(cep: string): Observable<CepAddressResponse> {
    const digits = cep.replace(/\D/g, '');
    return this.http.get<CepAddressResponse>(`${this.baseUrl}/cep/${digits}`);
  }
}
