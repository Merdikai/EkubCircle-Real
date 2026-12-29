import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Circle, CreateCircleRequest, StartCircleResponse, Payment, CircleSummary } from '../models';

@Injectable({
  providedIn: 'root'
})
export class CircleService {
  private http = inject(HttpClient);
  private readonly baseUrl = '/api/circles';

  getCircles(): Observable<Circle[]> {
    return this.http.get<Circle[]>(this.baseUrl);
  }

  discoverCircles(category?: string, search?: string): Observable<Circle[]> {
    let params = new HttpParams();
    if (category && category !== 'All') params = params.set('category', category);
    if (search?.trim()) params = params.set('search', search.trim());
    return this.http.get<Circle[]>(`${this.baseUrl}/discover`, { params });
  }

  getCircleById(id: number): Observable<Circle> {
    return this.http.get<Circle>(`${this.baseUrl}/${id}`);
  }

  createCircle(request: CreateCircleRequest): Observable<Circle> {
    return this.http.post<Circle>(this.baseUrl, request);
  }

  updateCircle(id: number, request: Partial<CreateCircleRequest>): Observable<Circle> {
    return this.http.put<Circle>(`${this.baseUrl}/${id}`, request);
  }

  deleteCircle(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  startCircle(id: number): Observable<StartCircleResponse> {
    return this.http.post<StartCircleResponse>(`${this.baseUrl}/${id}/start`, {});
  }

  getCircleHistory(id: number): Observable<Payment[]> {
    return this.http.get<Payment[]>(`${this.baseUrl}/${id}/history`);
  }

  getCircleSummary(id: number): Observable<CircleSummary> {
    return this.http.get<CircleSummary>(`${this.baseUrl}/${id}/summary`);
  }

  joinByInviteCode(inviteCode: string): Observable<Circle> {
    return this.http.post<Circle>(`${this.baseUrl}/join-by-code`, { inviteCode });
  }

  pauseCircle(id: number): Observable<Circle> {
    return this.http.post<Circle>(`${this.baseUrl}/${id}/pause`, {});
  }

  resumeCircle(id: number): Observable<Circle> {
    return this.http.post<Circle>(`${this.baseUrl}/${id}/resume`, {});
  }

  cancelCircle(id: number): Observable<Circle> {
    return this.http.post<Circle>(`${this.baseUrl}/${id}/cancel`, {});
  }

  regenerateInviteCode(id: number): Observable<{ inviteCode: string }> {
    return this.http.post<{ inviteCode: string }>(`${this.baseUrl}/${id}/regenerate-code`, {});
  }

  leaveCircle(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/leave`, {});
  }

  reorderMembers(id: number, orderedMemberIds: number[]): Observable<import('../models').CircleMember[]> {
    return this.http.put<import('../models').CircleMember[]>(`${this.baseUrl}/${id}/members/reorder`, { orderedMemberIds });
  }
}
