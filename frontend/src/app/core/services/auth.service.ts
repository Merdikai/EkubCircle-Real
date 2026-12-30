import { Injectable, signal, computed, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { User, UserRole, AuthSession, LoginRequest } from '../models';
import { NotificationService } from './notification.service';
import { LanguageService } from './language.service';

const STORAGE_KEY = 'ekub_auth_session';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private notificationService = inject(NotificationService);
  private languageService = inject(LanguageService);
  private readonly sessionSignal = signal<AuthSession | null>(this.loadStoredSession());

  // Public Signals
  readonly session = this.sessionSignal.asReadonly();
  readonly currentUser = computed(() => this.sessionSignal()?.user ?? null);
  readonly isAuthenticated = computed(() => {
    const s = this.sessionSignal();
    if (!s?.token) return false;
    if (s.expiresAt && Date.parse(s.expiresAt) <= Date.now()) return false;
    return true;
  });
  readonly isOrganizer = computed(() => {
    const role = this.currentUser()?.role?.toLowerCase();
    return role === 'organizer' || role === 'admin';
  });
  readonly isAdmin = computed(() => {
    const role = this.currentUser()?.role?.toLowerCase();
    return role === 'admin';
  });
  readonly isMember = computed(() => {
    const role = this.currentUser()?.role?.toLowerCase();
    return role === 'member';
  });

  isOrganizerOf(circle?: { createdByUserId?: number } | null): boolean {
    if (!circle) return false;
    const user = this.currentUser();
    if (!user) return false;
    if (circle.createdByUserId) {
      return circle.createdByUserId === user.id;
    }
    return this.isOrganizer();
  }

  normalizeRole(role?: string): UserRole {
    if (!role) return 'Member';
    const r = role.trim().toLowerCase();
    if (r === 'admin' || r === 'administrator') return 'Admin';
    if (r === 'organizer' || r === 'organizers') return 'Organizer';
    return 'Member';
  }

  constructor() {
    const current = this.sessionSignal();
    if (current?.user) {
      current.user.role = this.normalizeRole(current.user.role);
      this.syncLanguage(current.user.preferredLanguage);
      this.sessionSignal.set({ ...current });
    }
  }

  private syncLanguage(lang?: string): void {
    if (lang === 'am' || lang === 'en') {
      this.languageService.setLanguage(lang);
    }
  }

  setAuthenticatedSession(session: AuthSession): void {
    if (session?.user) {
      session.user.role = this.normalizeRole(session.user.role);
      this.syncLanguage(session.user.preferredLanguage);
    }
    this.notificationService.clear();
    this.sessionSignal.set(session);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    } catch {}
  }

  refreshCurrentUser(): Observable<User> {
    return this.http.get<User>('/api/auth/me').pipe(
      tap(user => {
        if (user) {
          user.role = this.normalizeRole(user.role);
          this.updateUserProfile(user);
          this.syncLanguage(user.preferredLanguage);
        }
      })
    );
  }

  loginApi(credentials: LoginRequest): Observable<AuthSession> {
    return this.http.post<AuthSession>('/api/auth/login', credentials).pipe(
      tap(session => this.setAuthenticatedSession(session))
    );
  }

  registerApi(data: { fullName: string; email: string; password: string; role: string; phoneNumber?: string }): Observable<AuthSession> {
    const safeRole = data.role?.toLowerCase() === 'organizer' ? 'Organizer' : 'Member';
    return this.http.post<AuthSession>('/api/auth/register', { ...data, role: safeRole }).pipe(
      tap(session => this.setAuthenticatedSession(session))
    );
  }

  updateUserProfile(partial: Partial<User>): void {
    const current = this.sessionSignal();
    if (!current) return;
    const updatedUser: User = { ...current.user, ...partial };
    const updatedSession: AuthSession = { ...current, user: updatedUser };
    this.sessionSignal.set(updatedSession);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(updatedSession));
    } catch {}
  }

  updateWalletBalance(delta: number): void {
    const current = this.sessionSignal();
    if (!current) return;

    const newBalance = Math.max(0, (current.user.walletBalance ?? 0) + delta);
    const updatedUser: User = { ...current.user, walletBalance: newBalance };
    const updatedSession: AuthSession = { ...current, user: updatedUser };

    this.sessionSignal.set(updatedSession);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(updatedSession));
    } catch {}
  }

  setWalletBalance(balance: number): void {
    const current = this.sessionSignal();
    if (!current) return;
    const updatedUser: User = { ...current.user, walletBalance: balance };
    const updatedSession: AuthSession = { ...current, user: updatedUser };
    this.sessionSignal.set(updatedSession);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(updatedSession));
    } catch {}
  }

  logout(): void {
    this.sessionSignal.set(null);
    this.notificationService.clear();
    try {
      localStorage.removeItem(STORAGE_KEY);
    } catch {}
    this.router.navigate(['/login']);
  }

  private loadStoredSession(): AuthSession | null {
    try {
      const stored = localStorage.getItem(STORAGE_KEY);
      if (stored) {
        const parsed = JSON.parse(stored) as AuthSession;
        if (!parsed?.token || (parsed.expiresAt && Date.parse(parsed.expiresAt) <= Date.now())) {
          localStorage.removeItem(STORAGE_KEY);
          return null;
        }
        return parsed;
      }
    } catch {
      return null;
    }
    return null;
  }
}
