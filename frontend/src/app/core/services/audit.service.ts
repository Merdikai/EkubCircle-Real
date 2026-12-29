import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AuditLog } from '../models';

@Injectable({
  providedIn: 'root'
})
export class AuditService {
  private http = inject(HttpClient);

  getCircleAuditLogs(circleId: number, limit = 50, severity?: string, action?: string): Observable<AuditLog[]> {
    let params = new HttpParams().set('limit', String(limit));
    if (severity && severity !== 'All') params = params.set('severity', severity);
    if (action && action !== 'All') params = params.set('action', action);
    return this.http.get<AuditLog[]>(`/api/circles/${circleId}/audit-logs`, { params });
  }

  getMyAuditLogs(limit = 50, severity?: string, action?: string): Observable<AuditLog[]> {
    let params = new HttpParams().set('limit', String(limit));
    if (severity && severity !== 'All') params = params.set('severity', severity);
    if (action && action !== 'All') params = params.set('action', action);
    return this.http.get<AuditLog[]>('/api/audit-logs', { params });
  }

  exportAuditLogsCsv(circleId?: number, severity?: string, action?: string): Observable<Blob> {
    let params = new HttpParams();
    if (circleId) params = params.set('circleId', String(circleId));
    if (severity && severity !== 'All') params = params.set('severity', severity);
    if (action && action !== 'All') params = params.set('action', action);
    return this.http.get('/api/audit-logs/export', { params, responseType: 'blob' });
  }
}
