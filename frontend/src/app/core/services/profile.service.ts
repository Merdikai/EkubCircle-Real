import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { User } from '../models';

export interface UpdateProfilePayload {
  fullName: string;
  phoneNumber?: string;
  bio?: string;
  preferredLanguage?: string;
  avatarUrl?: string;
}

export interface ChangePasswordPayload {
  currentPassword: string;
  newPassword: string;
}

@Injectable({
  providedIn: 'root'
})
export class ProfileService {
  private http = inject(HttpClient);

  updateProfile(payload: UpdateProfilePayload): Observable<User> {
    return this.http.put<User>('/api/profile', payload);
  }

  changePassword(payload: ChangePasswordPayload): Observable<{ success: boolean; message: string }> {
    return this.http.post<{ success: boolean; message: string }>('/api/profile/change-password', payload);
  }
}
