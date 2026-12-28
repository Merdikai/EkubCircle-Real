import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Payment, RecordPaymentRequest, PaymentHistoryFilter } from '../models';

@Injectable({
  providedIn: 'root'
})
export class PaymentService {
  private http = inject(HttpClient);

  recordPayment(request: RecordPaymentRequest): Observable<Payment> {
    const memberId = request.memberId || request.circleMemberId || 0;
    const payload = {
      roundId: request.roundId,
      memberId: memberId,
      circleMemberId: memberId,
      amount: request.amount,
      paymentMethod: request.paymentMethod || 'Cash',
      notes: request.notes || null,
      receiptUrl: request.receiptUrl || null,
      isLate: request.isLate || false
    };
    return this.http.post<Payment>(`/api/rounds/${request.roundId}/payments`, payload);
  }

  verifyPayment(paymentId: number): Observable<Payment> {
    return this.http.post<Payment>(`/api/payments/${paymentId}/verify`, {});
  }

  rejectPayment(paymentId: number, reason?: string): Observable<Payment> {
    return this.http.post<Payment>(`/api/payments/${paymentId}/reject`, { reason: reason || null });
  }

  getPayments(filter?: PaymentHistoryFilter): Observable<Payment[]> {
    if (filter?.circleId) {
      return this.http.get<Payment[]>(`/api/circles/${filter.circleId}/history`);
    }
    
    let params = new HttpParams();
    if (filter?.roundId) {
      params = params.set('roundId', filter.roundId.toString());
    }

    return this.http.get<Payment[]>('/api/payments', { params });
  }

  exportPaymentsCsv(circleId?: number, roundId?: number): Observable<Blob> {
    let params = new HttpParams();
    if (circleId) params = params.set('circleId', circleId.toString());
    if (roundId) params = params.set('roundId', roundId.toString());
    return this.http.get('/api/payments/export', { params, responseType: 'blob' });
  }
}
