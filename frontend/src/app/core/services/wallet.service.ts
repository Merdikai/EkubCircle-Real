import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { WalletSummary, WalletTransaction, WalletActionRequest } from '../models';

@Injectable({
  providedIn: 'root'
})
export class WalletService {
  private http = inject(HttpClient);
  private readonly apiUrl = '/api/wallet';

  getSummary(typeFilter?: string): Observable<WalletSummary> {
    let params = new HttpParams();
    if (typeFilter && typeFilter !== 'All') {
      params = params.set('type', typeFilter);
    }
    return this.http.get<WalletSummary>(this.apiUrl, { params });
  }

  deposit(request: WalletActionRequest): Observable<WalletTransaction> {
    return this.http.post<WalletTransaction>(`${this.apiUrl}/deposit`, request);
  }

  withdraw(request: WalletActionRequest): Observable<WalletTransaction> {
    return this.http.post<WalletTransaction>(`${this.apiUrl}/withdraw`, request);
  }
}
