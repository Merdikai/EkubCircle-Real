import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AuditLog } from '../models';

@Injectable({
  providedIn: 'root'
})
export class AuditService {
  private http = inject(HttpClient);

  getCircleAuditLogs(circleId: number, limit = 50): Observable<AuditLog[]> {
    const params = new HttpParams().set('limit', String(limit));
    return this.http.get<AuditLog[]>(`/api/circles/${circleId}/audit-logs`, { params });
  }

  getMyAuditLogs(limit = 50): Observable<AuditLog[]> {
    const params = new HttpParams().set('limit', String(limit));
    return this.http.get<AuditLog[]>('/api/audit-logs', { params });
  }
}
